using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;
using SixLabors.ImageSharp.ColorSpaces;

namespace ChatUI.Services;

public class SystemCheckService : ISystemCheckService
{
	public async Task<SystemCheckResult> RunAsync()
	{
		var r = new SystemCheckResult();

		if (OperatingSystem.IsWindows())
			await RunWindowsChecksAsync(r);
		else if (OperatingSystem.IsMacOS())
			await RunMacChecksAsync(r);
		else
			throw new PlatformNotSupportedException("Linux host not supported. Use WSL2.");

		return r;
	}

	// ----------------------------------------------------------------------
	// WINDOWS CHECKS
	// ----------------------------------------------------------------------
	private async Task RunWindowsChecksAsync(SystemCheckResult r)
	{
		// ------------------------------
		// Package Manager = winget
		// ------------------------------
		r.HasPackageManager = CommandExistsWindows("winget");

		// ------------------------------
		// WSL Installed?
		// ------------------------------
		r.HasWsl2 = await HasWslAsync();



	
		string? ditro = await DetectUbuntuInstalled();

		if (ditro != null)
		{
			r.UbuntuInstalled = true;
			r.distro = ditro;
		}
		else
		{
			r.UbuntuInstalled = false;
			r.distro = "";
		}

		//r.UbuntuInitialized = await DetectUbuntuInitializedAsync(); - not needed for podman

		// ------------------------------
		// Docker Engine inside WSL?
		// ------------------------------
		if (r.UbuntuInstalled == true)
		{
			r.HasDocker = await DetectPodmanInsideWslAsync(r.distro);
		}


		// ------------------------------
		// Foundry Runtime?
		// ------------------------------
		r.HasFoundry = await DetectFoundryAsync();

		// ------------------------------
		// Hardware
		// ------------------------------
		r.FreeDiskGb = GetFreeDiskGb();
		r.TotalRamGb = GetTotalRamGb();

		// ------------------------------
		// GPU Detection
		// ------------------------------
		await DetectGpuWindowsAsync(r);

		r.FoundryRecommendedTier = CalculateRecommendation(r);
	}

	private string CalculateRecommendation(SystemCheckResult r)
	{
		

		double ram = r.TotalRamGb ?? 0;
		double vram = r.GpuVramGb ?? 0;

		bool hasCuda = r.HasCuda == true;
		bool hasRocm = r.HasRocm == true;
		bool isUnifiedMemory = r.GpuBackend == "metal" ||  // Apple Silicon
							   r.GpuName?.Contains("APU", StringComparison.OrdinalIgnoreCase) == true ||
							   r.GpuName?.Contains("AMD", StringComparison.OrdinalIgnoreCase) == true ||
							   r.GpuName?.Contains("Radeon", StringComparison.OrdinalIgnoreCase) == true;

		// --------------------------------------------------------------
		// LARGE / HIGH-END: CUDA, ROCm, or unified memory > 48 GB
		// --------------------------------------------------------------
		if (hasCuda || hasRocm || (isUnifiedMemory && ram >= 48))
			return "small";

		// --------------------------------------------------------------
		// MID-TIER: RAM >= 24GB OR VRAM >= 4GB OR unified >= 16GB
		// --------------------------------------------------------------
		if (ram >= 24 || vram >= 4 || (isUnifiedMemory && ram >= 16))
			return "mini";

		// --------------------------------------------------------------
		// FALLBACK
		// --------------------------------------------------------------
		return "micro";
	}



	// ----------------------------------------------------------------------
	// MAC CHECKS
	// ----------------------------------------------------------------------
	private async Task RunMacChecksAsync(SystemCheckResult r)
	{
		r.HasPackageManager = CommandExistsMac("brew");
		r.HasDocker = CommandExistsMac("docker");
		r.HasFoundry = await DetectFoundryAsync();

		r.FreeDiskGb = GetFreeDiskGb();
		r.TotalRamGb = GetTotalRamGb();

		await DetectGpuMacAsync(r);
	}

	// ======================================================================
	// WINDOWS HELPERS
	// ======================================================================

	private async Task<bool> HasWslAsync()
	{
		try
		{
			var output = await RunWslHostAsync("--version");
			return output.Contains("WSL", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}

	private async Task<bool> DetectDockerInsideWsl()
	{
		try
		{
			// Try Ubuntu-24.04
			string out1 = await RunCmdWindowsAsync("wsl", "-d Ubuntu  -- docker --version");
			if (out1.Contains("Docker version")) return true;
		}
		catch { }

		try
		{
			// Try generic Ubuntu
			string out2 = await RunCmdWindowsAsync("wsl", "-d Ubuntu -- docker --version");
			if (out2.Contains("Docker version")) return true;
		}
		catch { }

		return false;
	}

	private async Task<bool> DetectPodmanInsideWslAsync(string distro)
	{
		try
		{
			var stdout= await RunCmdWindowsAsync("wsl", $"-d {distro} -e podman --version");
			return stdout.Contains("podman", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}






	private async Task<string?> DetectUbuntuInstalled()
	{
		// Query WSL distros (UTF-16 required for wsl.exe)
		var (stdout, stderr, code) = await RunWinUtf16WithCodeAsync("wsl", "-l -v");

		// If WSL failed or no output → assume no distros / no Ubuntu
		if (code != 0 || string.IsNullOrWhiteSpace(stdout))
			return null;

		// Look for Ubuntu-24.04
		if (stdout.Contains("Ubuntu-24.04", StringComparison.OrdinalIgnoreCase))
			return "Ubuntu-24.04";

		// Look for Ubuntu-24.04
		if (stdout.Contains("Ubuntu-24.04", StringComparison.OrdinalIgnoreCase))
			return "Ubuntu-24.04";

		// Look for generic Ubuntu fallback
		if (stdout.Contains("Ubuntu", StringComparison.OrdinalIgnoreCase))
			return "Ubuntu";

		return null;
	}

	public async Task<bool> DetectUbuntuInitializedAsync()
	{
		try
		{
			// -----------------------------------------------------------------
			// 1. Detect Ubuntu distro name (Ubuntu-24.04, Ubuntu, etc.)
			// -----------------------------------------------------------------
			var (listOut, listErr, listCode) = await RunWinUtf16WithCodeAsync("wsl", "-l -v");

			if (listCode != 0 || string.IsNullOrWhiteSpace(listOut))
				return false;

			string? distro = null;

			// Prefer versioned distros
			foreach (var line in listOut.Split('\n'))
			{
				var trimmed = line.Trim();
				if (trimmed.StartsWith("Ubuntu-24.04", StringComparison.OrdinalIgnoreCase) ||
					trimmed.StartsWith("Ubuntu-24.04", StringComparison.OrdinalIgnoreCase))
				{
					distro = trimmed.Split(' ')[0];
					break;
				}
			}

			// Fallback: plain Ubuntu
			if (distro == null &&
				listOut.Contains("Ubuntu", StringComparison.OrdinalIgnoreCase))
			{
				distro = "Ubuntu";
			}

			if (distro == null)
				return false;


			// -----------------------------------------------------------------
			// 2. Ask WSL who the default user is
			// -----------------------------------------------------------------
			var (whoOut, whoErr, whoCode) = await RunWinUtf16WithCodeAsync(
				"wsl",
				$"-d {distro} -- whoami"
			);

			if (whoCode != 0 || string.IsNullOrWhiteSpace(whoOut))
				return false;

			string user = whoOut.Trim().Trim('\r', '\n', '\0');

			// Fresh Ubuntu → always "root" until user runs first-time setup
			if (string.Equals(user, "root", StringComparison.OrdinalIgnoreCase))
				return false;


			// -----------------------------------------------------------------
			// 3. Check if /home/<user> exists
			// -----------------------------------------------------------------
			var (homeOut, _, homeCode) = await RunWinUtf16WithCodeAsync(
				"wsl",
				$"-d {distro} -- test -d /home/{user} && echo OK"
			);

			return homeCode == 0 && homeOut.Contains("OK", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return false;
		}
	}


	private bool CommandExistsWindows(string exe)
	{
		try
		{
			var psi = new ProcessStartInfo
			{
				FileName = "where",
				Arguments = exe,
				RedirectStandardOutput = true,
				UseShellExecute = false,
				CreateNoWindow = true,
				StandardOutputEncoding = Encoding.Unicode
			};

			using var p = Process.Start(psi)!;
			string output = p.StandardOutput.ReadToEnd().Trim();
			return !string.IsNullOrWhiteSpace(output);
		}
		catch
		{
			return false;
		}
	}

	// ======================================================================
	// MAC HELPERS
	// ======================================================================

	private bool CommandExistsMac(string exe)
	{
		try
		{
			var psi = new ProcessStartInfo
			{
				FileName = "which",
				Arguments = exe,
				RedirectStandardOutput = true,
				UseShellExecute = false
			};

			using var p = Process.Start(psi)!;
			return !string.IsNullOrWhiteSpace(p.StandardOutput.ReadToEnd()?.Trim());
		}
		catch
		{
			return false;
		}
	}

	// ======================================================================
	// FOUNDRY RUNTIME DETECTION
	// ======================================================================

	private async Task<bool> DetectFoundryAsync()
	{
		try
		{
			var output = await RunCmdWindowsAsync("foundry", "--version");
			return Regex.IsMatch(output, @"\d+\.\d+");
		}
		catch
		{
			return false;
		}
	}

	// ======================================================================
	// GPU DETECTION (Windows)
	// ======================================================================

	private async Task DetectGpuWindowsAsync(SystemCheckResult r)
	{
		try
		{
			string output = await RunCmdWindowsAsync(
				"powershell",
				"Get-CimInstance Win32_VideoController | Select-Object Name,AdapterRAM"
			);

			if (string.IsNullOrWhiteSpace(output)) return;

			r.GpuName = ExtractGpuName(output);
			r.GpuVramGb = ExtractGpuVram(output);

			r.GpuBackend = DetectGpuBackend(r.GpuName);
			r.HasCuda = r.GpuBackend == "cuda";
			r.HasRocm = r.GpuBackend == "rocm";
		}
		catch
		{
			// GPU detection optional
		}
	}

	private string? ExtractGpuName(string psOutput)
	{
		var match = Regex.Match(psOutput, @"Name\s*:\s*(.+)");
		return match.Success ? match.Groups[1].Value.Trim() : null;
	}

	private double? ExtractGpuVram(string psOutput)
	{
		var match = Regex.Match(psOutput, @"AdapterRAM\s*:\s*(\d+)");
		if (!match.Success) return null;

		long bytes = long.Parse(match.Groups[1].Value);
		return bytes / 1024d / 1024d / 1024d;
	}

	private string DetectGpuBackend(string? name)
	{
		if (name == null) return "cpu";

		string lower = name.ToLowerInvariant();
		if (lower.Contains("nvidia")) return "cuda";
		if (lower.Contains("radeon") || lower.Contains("amd")) return "rocm";

		return "cpu";
	}

	// ======================================================================
	// GPU DETECTION (macOS)
	// ======================================================================

	private async Task DetectGpuMacAsync(SystemCheckResult r)
	{
		try
		{
			var output = await RunCmdMacAsync("system_profiler", "SPDisplaysDataType");

			r.GpuName = ExtractMacGpuName(output);
			r.GpuVramGb = ExtractMacGpuVram(output);

			r.GpuBackend = r.GpuName?.Contains("Apple", StringComparison.OrdinalIgnoreCase) == true
				? "metal"
				: "cpu";
		}
		catch { }
	}

	private string? ExtractMacGpuName(string text)
	{
		var line = text
			.Split('\n')
			.FirstOrDefault(l => l.Trim().StartsWith("Chipset Model:", StringComparison.OrdinalIgnoreCase));

		return line?.Split(':').Last().Trim();
	}

	private double? ExtractMacGpuVram(string text)
	{
		var line = text
			.Split('\n')
			.FirstOrDefault(l => l.Contains("VRAM"));

		if (line == null) return null;

		var match = Regex.Match(line, @"(\d+)\s*GB");
		if (!match.Success) return null;

		return double.Parse(match.Groups[1].Value);
	}

	// ======================================================================
	// SYSTEM METRICS
	// ======================================================================

	private double GetFreeDiskGb()
	{
		try
		{
			var drive = new DriveInfo(Path.GetPathRoot(
				Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))!);

			return drive.AvailableFreeSpace / 1024d / 1024d / 1024d;
		}
		catch
		{
			return 0;
		}
	}

	private double GetTotalRamGb()
	{
		try
		{
			var output = RunCmdWindowsAsync("wmic", "OS get TotalVisibleMemorySize /Value").Result;
			var match = Regex.Match(output, @"TotalVisibleMemorySize=(\d+)");

			if (!match.Success) return 8;

			long kb = long.Parse(match.Groups[1].Value);
			return kb / 1024d / 1024d;
		}
		catch
		{
			return 8;
		}
	}

	// ======================================================================
	// EXECUTION HELPERS (ENCODING FIX)
	// ======================================================================

	/// <summary>
	/// Windows executables (wsl.exe, wmic, powershell, winget)
	/// emit UTF-16 LE when output is redirected.
	/// </summary>
	/// 


	private async Task<string> RunWslHostAsync(string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = "wsl.exe",
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true,
			StandardOutputEncoding = Encoding.Unicode, // <-- WSL.exe always returns UTF-16
			StandardErrorEncoding = Encoding.Unicode
		};

		using var p = Process.Start(psi)!;

		string stdout = await p.StandardOutput.ReadToEndAsync();
		string stderr = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync();

		if (p.ExitCode != 0)
			throw new Exception($"wsl {args} failed: {stderr}");

		return stdout.Trim();
	}


	private async Task<string> RunCmdWindowsAsync(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			CreateNoWindow = true
		};

		using var p = Process.Start(psi)!;

		string stdout = await p.StandardOutput.ReadToEndAsync();
		string stderr = await p.StandardError.ReadToEndAsync();

		await p.WaitForExitAsync();

		if (p.ExitCode != 0)
			throw new Exception($"{exe} failed: {stderr}");

		return stdout.Trim();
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

			// WSL outputs UTF-8 ALWAYS, even on Windows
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

	private async Task<(string stdout, string stderr, int code)> RunWinUtf16WithCodeAsync(string exe, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = exe,
			Arguments = args,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
			StandardOutputEncoding = Encoding.Unicode,
			StandardErrorEncoding = Encoding.Unicode
		};

		using var p = Process.Start(psi)!;
		string outp = await p.StandardOutput.ReadToEndAsync();
		string err = await p.StandardError.ReadToEndAsync();
		await p.WaitForExitAsync();
		return (outp.Trim(), err.Trim(), p.ExitCode);
	}

	/// <summary>
	/// macOS CLI programs use UTF-8.
	/// </summary>
	private async Task<string> RunCmdMacAsync(string exe, string args)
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
		string stdout = await p.StandardOutput.ReadToEndAsync();
		await p.WaitForExitAsync();

		return stdout.Trim();
	}
}
