using System.Diagnostics;

namespace ChatUI.Shared.Services;

public static class RestartWSLHelper
{
	/// <summary>
	/// Safely restarts WSL by terminating all distros and optionally relaunching the default one.
	/// This method must only be called AFTER all WSL commands (RunWslAsync / InstallAction) have completed.
	/// </summary>
	public static async Task RestartWSLAsync(bool restartDefaultDistro = true, int waitMs = 2500)
	{
		try
		{
			// --- 1) TERMINATE ALL DISTROS ---
			// This does not block on any pipe; it simply signals WSL to stop.
			RunDetached("wsl.exe", "--shutdown");

			// --- 2) WAIT FOR WSL TO STOP ---
			// Empirically stable: 1–3 seconds
			await Task.Delay(waitMs);

			if (restartDefaultDistro)
			{
				// --- 3) Relaunch default distro silently ---
				RunDetached("wsl.exe", "");
			}
		}
		catch
		{
			// We swallow failures; failing to restart WSL is not fatal.
		}
	}

	/// <summary>
	/// Starts a process completely detached from the current one.
	/// No stdout, stderr, or pipes — this is the critical part.
	/// </summary>
	private static void RunDetached(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = false,
			RedirectStandardError = false
		};

		Process.Start(psi);
	}
}
