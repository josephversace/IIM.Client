using System.Diagnostics;
using ChatUI.Shared.Services;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class MacProvisioner : IProvisioner
{
	public async Task ProvisionAsync(
		InstallContext ctx,
		IProgress<string> progress,
		CancellationToken ct)
	{
		progress.Report("Starting macOS provisioning...");

		// ---------------------------------------------------
		// 1. Ensure Colima is installed
		// ---------------------------------------------------
		if (!CommandExists("colima"))
		{
			progress.Report("Installing Colima via brew...");
			await Run("brew", "install colima", progress, ct);
		}

		// ---------------------------------------------------
		// 2. Ensure Docker CLI available (via brew)
		// ---------------------------------------------------
		if (!CommandExists("docker"))
		{
			progress.Report("Installing Docker CLI...");
			await Run("brew", "install docker", progress, ct);
		}

		// ---------------------------------------------------
		// 3. Start Colima VM (with CPU/memory tuned)
		// ---------------------------------------------------
		progress.Report("Starting Colima...");
		await Run("colima", "start --memory 8 --cpu 4 --mount", progress, ct);

		// ---------------------------------------------------
		// 4. Create ~/.iim/docker
		// ---------------------------------------------------
		string dockerDir = Path.Combine(ctx.InstallRoot, "docker");
		progress.Report($"Creating {dockerDir}...");
		Directory.CreateDirectory(dockerDir);

		// ---------------------------------------------------
		// 5. Copy docker-compose.yml
		// ---------------------------------------------------
		string localCompose = ctx.ComposeFilePath;
		string targetCompose = Path.Combine(dockerDir, "docker-compose.yml");

		progress.Report("Copying docker-compose.yml...");
		File.Copy(localCompose, targetCompose, overwrite: true);

		// ---------------------------------------------------
		// 6. Copy SeaweedFS volume config files
		// ---------------------------------------------------
		foreach (var level in ctx.Storage.Levels)
		{
			string safe = level.Name.ToLower().Replace(" ", "-");
			string sourceToml = Path.Combine(ctx.InstallRoot, "seaweed", "volumes", $"{safe}.toml");
			string destToml = Path.Combine(dockerDir, $"volume-{safe}.toml");

			progress.Report($"Copying SeaweedFS config for tier '{level.Name}'...");
			File.Copy(sourceToml, destToml, overwrite: true);
		}

		// ---------------------------------------------------
		// 7. Start docker compose stack
		// ---------------------------------------------------
		progress.Report("Bringing up container stack...");
		await Run("docker",
			$"compose -f \"{targetCompose}\" up -d",
			progress,
			ct);

		// ---------------------------------------------------
		// 8. Configure auto-start (brew services)
		// ---------------------------------------------------
		progress.Report("Registering Colima for auto-start...");
		await Run("brew", "services start colima", progress, ct);

		// ---------------------------------------------------
		// 9. Health checks
		// ---------------------------------------------------
		progress.Report("Running health checks...");
		await HealthCheck(ctx, progress, ct);

		progress.Report("macOS provisioning complete!");
	}

	// ==========================================================================
	// HEALTH CHECKS (mirrors Windows)
	// ==========================================================================
	private async Task HealthCheck(InstallContext ctx, IProgress<string> progress, CancellationToken ct)
	{
		await WaitForUrl("http://localhost:6333/healthz", "Qdrant", progress, ct);
		await WaitForUrl("http://localhost:8888/", "SeaweedFS Filer", progress, ct);
		await WaitForUrl("http://localhost:5001/healthz", "Docling", progress, ct);
	}

	private async Task WaitForUrl(string url, string name, IProgress<string> progress, CancellationToken ct)
	{
		using var client = new HttpClient();

		for (int i = 0; i < 30; i++)
		{
			try
			{
				var resp = await client.GetAsync(url, ct);
				if (resp.IsSuccessStatusCode)
				{
					progress.Report($"{name} is healthy.");
					return;
				}
			}
			catch { }

			progress.Report($"Waiting for {name}...");
			await Task.Delay(1000, ct);
		}

		throw new Exception($"{name} failed health check: {url}");
	}

	// ==========================================================================
	// EXEC HELPERS
	// ==========================================================================
	private bool CommandExists(string cmd)
	{
		try
		{
			var psi = new ProcessStartInfo
			{
				FileName = "which",
				Arguments = cmd,
				RedirectStandardOutput = true,
				UseShellExecute = false
			};

			using var p = Process.Start(psi);
			return !string.IsNullOrWhiteSpace(p?.StandardOutput.ReadToEnd());
		}
		catch
		{
			return false;
		}
	}

	private async Task Run(string exe, string args, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report($"{exe} {args}");

		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			UseShellExecute = false
		};

		using var p = Process.Start(psi) ?? throw new Exception("Failed to start process");
		string error = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync(ct);

		if (p.ExitCode != 0)
			throw new Exception($"{exe} failed: {error}");
	}
}
