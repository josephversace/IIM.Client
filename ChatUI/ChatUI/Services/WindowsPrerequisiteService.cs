using System;
using System.Diagnostics;
using System.Text;
using ChatUI.Shared.Services;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class WindowsPrerequisiteService : IPrerequisiteService
{
	private readonly Action<string>? _progress;

	public WindowsPrerequisiteService(Action<string>? progress = null)
	{
		_progress = progress;
	}

	private void Report(string msg) => _progress?.Invoke(msg);

	// ===================================================================
	// PUBLIC INSTALL STEPS
	// ===================================================================

	public async Task InstallWsl2Async(SystemCheckResult check, IProgress<string> p, CancellationToken ct)
	{
		p.Report("Installing WSL2…");
		await RunWinUtf16Async("wsl", "--install");
		p.Report("WSL installation triggered. A reboot may be required.");
	}

	public async Task InstallContainerRuntimeAsync(SystemCheckResult check, IProgress<string> p, CancellationToken ct)
	{
		p.Report("Detecting Ubuntu…");

		string distro = await DetectOrInstallUbuntuAsync(p, ct);

		p.Report($"Using distro: {distro}");

		if (!await IsUbuntuInitializedAsync(distro))
		{
			//await InitializeUbuntuAsync(check, p, ct);
			//p.Report("Ubuntu not initialized. Please run Ubuntu once to create a user account.");
			//return;
		}

		// ------------------------------------------------------
		// Enable systemd
		// ------------------------------------------------------
		if (!await IsSystemdEnabledAsync(distro, ct))
		{
			p.Report("Enabling systemd inside WSL…");
			await EnableSystemdAsync(distro, ct);

			p.Report("Restarting WSL for systemd…");
			await RunWinUtf16Async("wsl", "--shutdown");

			// Wait for WSL to restart
			await Task.Delay(3000, ct);
		}

		// ------------------------------------------------------
		// Configure passwordless sudo
		// ------------------------------------------------------
		p.Report("Configuring passwordless sudo…");

		await RunWslUtf8Async(
			distro,
			"bash -c \"echo '$(whoami) ALL=(ALL) NOPASSWD:ALL' | sudo tee /etc/sudoers.d/99-nopasswd > /dev/null\"",
			ct
		);

		// ------------------------------------------------------
		// Podman install
		// ------------------------------------------------------
		await InstallPodmanInsideWslAsync(distro, p, ct);

		// ------------------------------------------------------
		// Create docker alias for compatibility
		// ------------------------------------------------------
		p.Report("Creating docker alias for podman…");

		await RunWslUtf8Async(
			distro,
			"bash -c \"echo 'alias docker=podman' >> ~/.bashrc\"",
			ct
		);

		await RunWslUtf8Async(
			distro,
			"bash -c \"echo 'alias docker-compose=podman-compose' >> ~/.bashrc\"",
			ct
		);

		p.Report("Podman installation complete.");
	}

	public async Task InstallFoundryAsync(SystemCheckResult check, IProgress<string> p, CancellationToken ct)
	{
		p.Report("Installing Microsoft Foundry Local runtime…");
		await RunWinUtf16Async(
			"winget",
			"install --id Microsoft.FoundryLocal --source winget --silent"
		);


		p.Report("Foundry installed successfully.");
	}




	// ===================================================================
	// UBUNTU DETECTION + INSTALLATION
	// ===================================================================

	private async Task<string> DetectOrInstallUbuntuAsync(IProgress<string> p, CancellationToken ct)
	{
		var (stdout, stderr, code) = await RunWinUtf16WithCodeAsync("wsl", "-l -v");

		if (code != 0 && code != 1 || string.IsNullOrWhiteSpace(stdout))
		{
			p.Report("No WSL distros found. Installing Ubuntu-24.04…");
			await InstallUbuntuUnattendedAsync(p, ct);
			return "Ubuntu-24.04";
		}

		if (stdout.Contains("Ubuntu-22.04", StringComparison.OrdinalIgnoreCase))
		{
			p.Report("Found Ubuntu-22.04.");
			return "Ubuntu-22.04";
		}

		if (stdout.Contains("Ubuntu", StringComparison.OrdinalIgnoreCase))
		{
			p.Report("Found Ubuntu.");
			return "Ubuntu";
		}

		p.Report("Ubuntu not found — installing Ubuntu-24.04…");
		await InstallUbuntuUnattendedAsync(p, ct);
		return "Ubuntu-24.04";
	}

	private async Task InstallUbuntuUnattendedAsync(IProgress<string> p, CancellationToken ct)
	{
		// Install without launching interactive setup
		p.Report("  Downloading Ubuntu-24.04…");
		await RunWinUtf16Async("wsl", "--install -d Ubuntu-24.04 --no-launch");

		// Wait for install to complete
		await Task.Delay(5000, ct);

		// Configure to run as root (no interactive user creation)
		p.Report("  Configuring default user…");
		await RunWinUtf16Async("wsl",
			"-d Ubuntu-24.04 -u root -- bash -c \"echo -e '[user]\\ndefault=root' > /etc/wsl.conf\"");

		// Terminate to apply wsl.conf changes
		await RunWinUtf16Async("wsl", "--terminate Ubuntu-24.04");

		// Brief pause before continuing
		await Task.Delay(2000, ct);

		p.Report("  Ubuntu-24.04 ready.");
	}

	public async Task<bool> IsUbuntuInitializedAsync(string distro)
	{
		try
		{
			var (stdout, stderr, code) = await RunCmdWindowsAsync3(
				"wsl",
				$"-d {distro} -- whoami"
			);

			if (code != 0 || string.IsNullOrWhiteSpace(stdout))
				return false;

			string user = stdout.Trim();

			if (string.Equals(user, "root", StringComparison.OrdinalIgnoreCase))
				return false;

			var (homeStd, homeErr, homeCode) = await RunCmdWindowsAsync3(
				"wsl",
				$"-d {distro} -- test -d /home/{user} && echo OK"
			);

			return homeCode == 0 && homeStd.Contains("OK", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	public Task InitializeUbuntuAsync(SystemCheckResult check, IProgress<string> p, CancellationToken ct)
	{
		p.Report("Launching Ubuntu console…");

		Process.Start(new ProcessStartInfo
		{
			FileName = "wsl.exe",
			Arguments = "-d Ubuntu-24.04",
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		});

		p.Report("Please complete the Ubuntu first-run username/password setup.");
		return Task.CompletedTask;
	}

	// ===================================================================
	// SYSTEMD
	// ===================================================================

	private async Task<bool> IsSystemdEnabledAsync(string distro, CancellationToken ct)
	{
		try
		{
			string output = await RunWslUtf8Async(
				distro,
				"grep -i 'systemd=true' /etc/wsl.conf 2>/dev/null || echo ''",
				ct
			);

			return output.Contains("systemd=true", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private async Task EnableSystemdAsync(string distro, CancellationToken ct)
	{
		await RunWslUtf8Async(
			distro,
			"bash -c \"echo -e '[boot]\\nsystemd=true' | sudo tee /etc/wsl.conf > /dev/null\"",
			ct
		);
	}

	// ===================================================================
	// PODMAN INSTALL
	// ===================================================================

	private async Task InstallPodmanInsideWslAsync(string distro, IProgress<string> p, CancellationToken ct)
	{
		const string aptEnv = "DEBIAN_FRONTEND=noninteractive";

		p.Report("Updating apt index…");
		await RunWslUtf8Async(distro, $"{aptEnv} apt-get update -y", ct);

		p.Report("Installing Podman…");
		await RunWslUtf8Async(distro,
			$"{aptEnv} apt-get install -y -o Dpkg::Options::='--force-confdef' -o Dpkg::Options::='--force-confold' podman podman-compose", ct);

		p.Report("Configuring Podman registries…");
		await RunWslUtf8Async(distro,
			"bash -c 'mkdir -p /etc/containers/registries.conf.d && echo unqualified-search-registries = [\\\"docker.io\\\"] > /etc/containers/registries.conf.d/00-unqualified-search.conf'",
			ct);

		// Create network for container name resolution (DNS enabled by default)
		p.Report("Creating container network…");
		await RunWslUtf8Async(distro,
			"podman network create iim-network 2>/dev/null || true", ct);

		p.Report("Verifying Podman installation…");
		var podmanVersion = await RunWslUtf8Async(distro, "podman --version", ct);
		p.Report($"  ✓ {podmanVersion}");

		var composeVersion = await RunWslUtf8Async(distro, "podman-compose --version", ct);
		p.Report($"  ✓ {composeVersion}");
	}
	// ===================================================================
	// COMMAND HELPERS
	// ===================================================================

	private async Task<string> RunWinUtf16Async(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.Unicode,
			StandardErrorEncoding = Encoding.Unicode
		};

		using var p = Process.Start(psi)!;
		string outp = await p.StandardOutput.ReadToEndAsync();
		string err = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync();

		if (p.ExitCode != 0)
			throw new Exception($"{exe} {args} failed: {err}");

		return outp.Trim();
	}

	private async Task<(string stdout, string stderr, int code)> RunWinUtf16WithCodeAsync(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.Unicode,
			StandardErrorEncoding = Encoding.Unicode
		};

		using var p = Process.Start(psi)!;
		string outp = await p.StandardOutput.ReadToEndAsync();
		string err = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync();
		return (outp.Trim(), err.Trim(), p.ExitCode);
	}

	private async Task<string> RunWslUtf8Async(string distro, string cmd, CancellationToken ct, bool runAsRoot = false)
	{
		var psi = new ProcessStartInfo
		{
			FileName = "wsl",
			Arguments = runAsRoot
				? $"-d {distro} -u root -- {cmd}"
				: $"-d {distro} -- {cmd}",
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};

		using var p = Process.Start(psi)!;
		string outp = await p.StandardOutput.ReadToEndAsync();
		string err = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync(ct);

		if (p.ExitCode != 0)
			throw new Exception($"WSL CMD failed:\n{cmd}\n{err}");

		return outp.Trim();
	}

	private async Task<(string stdout, string stderr, int exitCode)> RunCmdWindowsAsync3(
		string exe,
		string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};

		using var p = Process.Start(psi)
			?? throw new Exception($"Failed to start process: {exe}");

		string stdout = await p.StandardOutput.ReadToEndAsync();
		string stderr = await p.StandardError.ReadToEndAsync();

		await p.WaitForExitAsync();

		return (stdout.Trim(), stderr.Trim(), p.ExitCode);
	}
}