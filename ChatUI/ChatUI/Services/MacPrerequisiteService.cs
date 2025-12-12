using System.Diagnostics;
using ChatUI.Shared.Services;
using IIM.Shared.Models;

namespace ChatUI.Services;

public class MacPrerequisiteService : IPrerequisiteService
{
	private Action<string>? _progress;

	public MacPrerequisiteService(Action<string>? progress = null)
	{
		_progress = progress;
	}

	public void SetProgress(Action<string> progress)
		=> _progress = progress;

	private void Report(string msg)
		=> _progress?.Invoke(msg);


	// ------------------------------------------------------------
	// 1. Install WSL2 (not applicable on macOS)
	// ------------------------------------------------------------
	public async Task InstallWsl2Async(SystemCheckResult check, IProgress<string> p, CancellationToken ct)
		 => throw new PlatformNotSupportedException();

	// ------------------------------------------------------------
	// 2. Install Container Runtime (Colima)
	// ------------------------------------------------------------
	public async Task InstallContainerRuntimeAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Checking for Colima...");

		if (!CommandExists("colima"))
		{
			progress.Report("Installing Colima via Homebrew...");
			await Run("brew", "install colima");
		}

		progress.Report("Starting Colima (8GB RAM, 4 CPUs)...");
		await Run("colima", "start --memory 8 --cpu 4");

		progress.Report("Colima is ready.");
	}

	// ------------------------------------------------------------
	// 3. Install Foundry Runtime (placeholder)
	// ------------------------------------------------------------
	public async Task InstallFoundryAsync(SystemCheckResult check, IProgress<string> progress, CancellationToken ct)
	{
		progress.Report("Installing Microsoft Foundry…");
		await Run("brew", "tap microsoft/foundrylocal");
		await Run("brew", "install foundrylocal");
	}

	// ------------------------------------------------------------
	// Helpers
	// ------------------------------------------------------------

	private bool CommandExists(string cmd)
	{
		try
		{
			var p = Process.Start(new ProcessStartInfo
			{
				FileName = "which",
				Arguments = cmd,
				RedirectStandardOutput = true,
				UseShellExecute = false
			});

			string output = p?.StandardOutput.ReadToEnd()?.Trim() ?? "";
			return !string.IsNullOrWhiteSpace(output);
		}
		catch
		{
			return false;
		}
	}

	private async Task Run(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false
		};

		using var p = Process.Start(psi)!;
		string stderr = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync();

		if (p.ExitCode != 0)
			throw new Exception($"{exe} {args} failed:\n{stderr}");
	}
}
