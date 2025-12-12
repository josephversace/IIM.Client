using System.Diagnostics;
using ChatUI.Shared.Services;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class WindowsProvisioner : IProvisioner
{
	public async Task ProvisionAsync(
		InstallContext ctx,
		IProgress<string> progress,
		CancellationToken ct)
	{
		progress.Report("Starting Windows provisioning (Podman mode)...");

		// 1. Ensure WSL is up-to-date
		progress.Report("Ensuring WSL2 is ready...");
		await RunCmd("wsl", "--update", ct);

		// 2. Ensure Ubuntu exists
		string distro = await EnsureUbuntu(progress, ct);

		// 3. Install Podman + Podman Compose
		await EnsurePodmanInstalled(distro, progress, ct);

		// 4. Enable podman.socket (Docker API compatibility)
		await EnablePodmanSocket(distro, progress, ct);

		// 5. Write docker-compose.yml + configs inside WSL
		await WriteFilesToWsl(ctx, distro, progress, ct);

		// 6. Start stack using podman-compose
		await StartPodmanStack(distro, progress, ct);

		// 7. Port forwarding (unchanged)
		await ConfigurePortProxy(distro, progress, ct);

		// 8. Health checks
		await HealthCheck(ctx, progress, ct);

		progress.Report("Provisioning complete — Podman stack is running!");
	}

	// -----------------------------------------------------------
	// STEP 1 — Ensure Ubuntu exists
	// -----------------------------------------------------------
	private async Task<string> EnsureUbuntu(IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Checking WSL distributions...");

		string list = await RunCmd("wsl", "-l -v", ct);

		if (list.Contains("Ubuntu-24.04"))
		{
			progress.Report("Using existing Ubuntu-24.04");
			return "Ubuntu-24.04";
		}

		if (list.Contains("Ubuntu"))
		{
			progress.Report("Using existing Ubuntu distro");
			return "Ubuntu";
		}

		// Install automatically
		progress.Report("Installing Ubuntu-24.04 via wsl --install...");
		await RunCmd("wsl", "--install -d Ubuntu-24.04 --no-launch", ct);

		progress.Report("Waiting for Ubuntu installation...");
		await Task.Delay(6000);

		return "Ubuntu-24.04";
	}

	// -----------------------------------------------------------
	// STEP 2 — Install Podman + Podman Compose
	// -----------------------------------------------------------
	private async Task EnsurePodmanInstalled(string distro, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Checking for Podman...");

		string check = await RunWsl(distro, "which podman || true", ct);

		if (check.Contains("/usr/bin/podman"))
		{
			progress.Report("Podman already installed.");
			return;
		}

		progress.Report("Installing Podman...");
		await RunWsl(distro, "sudo apt-get update -y", ct);
		await RunWsl(distro,
			"sudo apt-get install -y podman podman-compose uidmap", ct);

		progress.Report("Podman installed successfully.");
	}

	// -----------------------------------------------------------
	// STEP 3 — Enable podman.socket (Docker API compatibility)
	// -----------------------------------------------------------
	private async Task EnablePodmanSocket(string distro, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Enabling Podman Docker-compatible API...");

		// systemd is now supported in WSL2 by default (WSL kernel)
		await RunWsl(distro, "sudo systemctl enable --now podman.socket", ct);

		// Symlink docker.sock → podman.sock
		await RunWsl(distro,
			"sudo ln -sfn /run/podman/podman.sock /var/run/docker.sock",
			ct);

		progress.Report("Podman socket active (Docker API available).");
	}

	// -----------------------------------------------------------
	// STEP 4 — Copy docker-compose.yml + configs
	// -----------------------------------------------------------
	private async Task WriteFilesToWsl(
		InstallContext ctx,
		string distro,
		IProgress<string> progress,
		CancellationToken ct)
	{
		progress.Report("Creating /home/iim/docker directory...");
		await RunWsl(distro, "mkdir -p /home/iim/docker", ct);

		// Convert Windows path → WSL
		string winCompose = ctx.ComposeFilePath;
		string wslComposePath = winCompose
			.Replace("\\", "/")
			.Replace("C:", "/mnt/c");

		progress.Report("Copying docker-compose.yml into WSL...");
		await RunWsl(distro,
			$"cp \"{wslComposePath}\" /home/iim/docker/docker-compose.yml", ct);

		// Copy SeaweedFS configs
		foreach (var level in ctx.Storage.Levels)
		{
			string safe = level.Name.ToLower().Replace(" ", "-");

			string tomlPath = $"{ctx.InstallRoot}/seaweed/volumes/{safe}.toml"
				.Replace("\\", "/")
				.Replace("C:", "/mnt/c");

			progress.Report($"Copying SeaweedFS config for {level.Name}...");

			await RunWsl(distro, $"mkdir -p /home/iim/docker/seaweed/{safe}", ct);
			await RunWsl(distro,
				$"cp \"{tomlPath}\" /home/iim/docker/seaweed/{safe}/volume.toml", ct);
		}

		progress.Report("Configuration files copied.");
	}

	// -----------------------------------------------------------
	// STEP 5 — Start docker-compose file using podman-compose
	// -----------------------------------------------------------
	private async Task StartPodmanStack(string distro, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Launching stack via Podman Compose...");

		await RunWsl(distro,
			"cd /home/iim/docker && podman-compose up -d",
			ct);

		progress.Report("Podman stack started.");
	}

	// -----------------------------------------------------------
	// STEP 6 — Port forwarding on Windows (unchanged)
	// -----------------------------------------------------------
	private async Task ConfigurePortProxy(string distro, IProgress<string> progress, CancellationToken ct)
	{
		string ip = (await RunWsl(distro, "hostname -I", ct))
			.Trim().Split(' ')[0];

		string[] ports = { "6333", "5001", "8888", "5432" };

		foreach (var port in ports)
		{
			progress.Report($"Forwarding port {port} to WSL...");

			await RunCmd("netsh",
				$"interface portproxy add v4tov4 listenport={port} listenaddress=127.0.0.1 connectport={port} connectaddress={ip}",
				ct);
		}
	}

	// -----------------------------------------------------------
	// STEP 7 — Health Checks (unchanged)
	// -----------------------------------------------------------
	private async Task HealthCheck(InstallContext ctx, IProgress<string> progress, CancellationToken ct)
	{
		using HttpClient http = new();

		async Task Wait(string url)
		{
			for (int i = 0; i < 30; i++)
			{
				try
				{
					var resp = await http.GetAsync(url, ct);
					if (resp.IsSuccessStatusCode) return;
				}
				catch { }

				progress.Report($"Waiting for {url}...");
				await Task.Delay(1000);
			}

			throw new Exception($"Service did not become healthy: {url}");
		}

		progress.Report("Checking Qdrant...");
		await Wait("http://localhost:6333/healthz");

		progress.Report("Checking SeaweedFS...");
		await Wait("http://localhost:8888/");

		progress.Report("Checking Docling...");
		await Wait("http://localhost:5001/healthz");
	}

	// -----------------------------------------------------------
	// COMMAND HELPERS (your existing pattern)
	// -----------------------------------------------------------
	private static async Task<string> RunWsl(string distro, string cmd, CancellationToken ct)
		=> await RunCmd("wsl", $"-d {distro} -- {cmd}", ct);

	private static async Task<string> RunCmd(string exe, string args, CancellationToken ct)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			UseShellExecute = false
		};

		using var p = Process.Start(psi) ?? throw new Exception("Failed to start process.");

		string stdout = await p.StandardOutput.ReadToEndAsync();
		string stderr = await p.StandardError.ReadToEndAsync();

		await p.WaitForExitAsync(ct);

		if (p.ExitCode != 0)
			throw new Exception($"{exe} {args} failed: {stderr}");

		return stdout;
	}
}
