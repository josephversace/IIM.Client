using System.Diagnostics;
using System.Xml;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;
using ChatUI.Extensions;
using ChatUI.Shared.Services;


namespace ChatUI.Services;

public class InstallerService : IInstallerService
{
	public event Action<string>? OnLog;
	public event Action<int>? OnProgress;
	private readonly ISeaweedTomlWriter TomlWriter;
	private readonly SecretsService SecretsService;

	public InstallerService(ISeaweedTomlWriter tomlWriter, SecretsService secretsService)
	{
		TomlWriter = tomlWriter;
		SecretsService = secretsService;
	}

	private void Log(string msg)
	{
		OnLog?.Invoke(msg);
		Console.WriteLine(msg);
	}

	private void Progress(int pct) => OnProgress?.Invoke(pct);

	public async Task RunInstallerAsync(InstallContext ctx)
	{
		// --- VALIDATION ---
		if (ctx == null)
			throw new ArgumentNullException(nameof(ctx));

		if (string.IsNullOrWhiteSpace(ctx.InstallRoot))
			throw new Exception("InstallContext.InstallRoot is null or empty.");

		if (string.IsNullOrWhiteSpace(ctx.ComposeFilePath))
			throw new Exception("InstallContext.ComposeFilePath is null or empty.");

		if (string.IsNullOrWhiteSpace(ctx.ApiSettingsPath))
			throw new Exception("InstallContext.ApiSettingsPath is null or empty.");

		if (ctx.DockerComposeYaml == null)
			throw new Exception("DockerComposeYaml was not generated before installer.");

		if (ctx.AppSettingsJson == null)
			throw new Exception("AppSettingsJson was not generated before installer.");

	

		Directory.CreateDirectory(ctx.InstallRoot);

		Progress(5);

		Log("Creating configuration files…");

		await File.WriteAllTextAsync(ctx.ComposeFilePath, ctx.DockerComposeYaml);
		await File.WriteAllTextAsync(ctx.ApiSettingsPath, ctx.AppSettingsJson);


		TomlWriter.WriteAll(ctx);

		CopyModels(ctx);

		PrepareDoclingService(ctx);

		PrepareApiService(ctx);

		File.Copy(ctx.ApiSettingsPath, Path.Combine(ctx.InstallRoot, "api", "appsettings.json"), true);

		Progress(15);


		Log("Building Docling ML base image (this may take a few minutes)…");
		var dockerContextPath = ToWslPath(Path.Combine(ctx.InstallRoot, "DoclingService"));
		var dockerfileMlPath = ToWslPath(Path.Combine(ctx.InstallRoot, "DoclingService", "Dockerfile.mlfile"));
		await RunShellAsync("podman", $"build -t iim/docling-ml-base:1.0 -f \"{dockerfileMlPath}\" \"{dockerContextPath}\"");

		Log("Building Docling service image…");
		await RunShellAsync("podman", $"build -t iim/docling-service:1.0 \"{dockerContextPath}\"");

		Progress(20);
		Log("Starting containers…");

		var composeCmd = GetComposeCommand();
		Log("Stopping any existing containers…");
		await RunShellWithOutputAsync(composeCmd, $"-f \"{ToWslPath(ctx.ComposeFilePath)}\" down");

		Log("Starting containers…");
		await RunShellAsync(composeCmd, $"-f \"{ToWslPath(ctx.ComposeFilePath)}\" up -d");
		Progress(25);


		Progress(45);
		Log("Waiting for containers to be healthy…");

		await WaitForContainersAsync();

		Progress(55);
		Log("Starting CAILE WebAPI…");

		await StartApiAsync(ctx);

		Progress(75);
		Log("Waiting for API health…");

		await WaitForApiHealthAsync();

		Progress(100);
		Log("Installation complete.");
	}

	private string GetComposeCommand()
	{
		if (OperatingSystem.IsWindows())
			return "podman-compose";

		if (OperatingSystem.IsMacOS())
			return "docker compose";

		throw new PlatformNotSupportedException("Linux host not supported. Use WSL2.");
	}


	public void PrepareDoclingService(InstallContext ctx)
	{
		// The source directory is where the Docling build files are packaged with your app
		string sourceDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DoclingService");

		// The destination directory is where the docker-compose.yml file expects the build context
		string destinationDirectory = Path.Combine(ctx.InstallRoot, "DoclingService");

		// Copy the entire directory recursively, overwriting any existing files
		try
		{
			DirectoryExtensions.CopyDirectoryRecursive(sourceDirectory, destinationDirectory, true);
			Console.WriteLine($"✅ Docling build files copied to: {destinationDirectory}");
		}
		catch (Exception ex)
		{
			// Handle errors, such as permissions issues or missing files
			throw new InvalidOperationException($"Failed to copy Docling service files: {ex.Message}", ex);
		}
	}

	public void CopyModels(InstallContext ctx)
	{
		// The source directory is where the Docling build files are packaged with your app
		string sourceDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "models");

		// The destination directory is where the docker-compose.yml file expects the build context
		string destinationDirectory = Path.Combine(ctx.InstallRoot, "models");

		// Copy the entire directory recursively, overwriting any existing files
		try
		{
			DirectoryExtensions.CopyDirectoryRecursive(sourceDirectory, destinationDirectory, true);
			Console.WriteLine($"Model files copied to: {destinationDirectory}");
		}
		catch (Exception ex)
		{
			// Handle errors, such as permissions issues or missing files
			throw new InvalidOperationException($"Failed to copy model files: {ex.Message}", ex);
		}
	}

	public void PrepareApiService(InstallContext ctx)
	{

		foreach (var proc in Process.GetProcessesByName("IIM.Api"))
		{
			try
			{
				proc.Kill();
				proc.WaitForExit(5000);
			}
			catch { }
		}


		string sourceDirectory;

		if (OperatingSystem.IsWindows())
			sourceDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Api");
		else if (OperatingSystem.IsMacOS())
			sourceDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Api-mac");
		else
			throw new PlatformNotSupportedException("Linux host not supported. Use WSL2.");

		string destinationDirectory = Path.Combine(ctx.InstallRoot, "api");

		try
		{
			DirectoryExtensions.CopyDirectoryRecursive(sourceDirectory, destinationDirectory, true);
			Console.WriteLine($"✅ API files copied to: {destinationDirectory}");
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException($"Failed to copy API files: {ex.Message}", ex);
		}
	}

	private async Task WaitForContainersAsync(int maxAttempts = 30)
	{
		var endpoints = new[]
		{
		("Postgres", "localhost", 5432, false),
		("Qdrant", "localhost", 6333, true),
		("SeaweedFS", "localhost", 9333, true),
		("Redis", "localhost", 6379, false),
		("Neo4j", "localhost", 7474, true),
		("Docling", "localhost", 5001, true)
	};

		using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };

		foreach (var (name, host, port, useHttp) in endpoints)
		{
			Log($"Waiting for {name}…");
			for (int i = 0; i < maxAttempts; i++)
			{
				try
				{
					if (useHttp)
					{
						var url = name switch
						{
							"Docling" => $"http://{host}:{port}/health",
							"Neo4j" => $"http://{host}:{port}",
							_ => $"http://{host}:{port}"
						};

						var response = await client.GetAsync(url);
						if (response.IsSuccessStatusCode)
						{
							Log($"  ✓ {name} ready");
							break;
						}
					}
					else
					{
						using var tcp = new System.Net.Sockets.TcpClient();
						await tcp.ConnectAsync(host, port);
						Log($"  ✓ {name} ready");
						break;
					}
				}
				catch
				{
					if (i == maxAttempts - 1)
						throw new Exception($"{name} failed to start");
					await Task.Delay(1000);
				}
			}
		}
	}

	private async Task StartApiAsync(InstallContext ctx)
	{
		string dir = Path.Combine(ctx.InstallRoot, "api");
		string exe = OperatingSystem.IsWindows() ? "IIM.Api.exe" : "IIM.Api";
		string apiPath = Path.Combine(dir, exe);

		if (!File.Exists(apiPath))
		{
			Log("API not found at expected location. Skipping API start.");
			return;
		}

		// Ensure executable permissions on macOS/Linux
		if (!OperatingSystem.IsWindows())
		{
			Log("Setting executable permissions on API...");
			await RunShellAsync("chmod", $"+x \"{apiPath}\"");
		}

		// Build ProcessStartInfo
		var psi = new ProcessStartInfo
		{
			FileName = apiPath,
			Arguments = $"--urls \"{ctx.ApiUrl}\"",
			WorkingDirectory = dir,

			// These 3 lines enforce a hidden window on Windows,
			// and still work correctly on macOS/Linux.
			UseShellExecute = false,
			CreateNoWindow = true,
			WindowStyle = ProcessWindowStyle.Hidden,

			// Do NOT redirect output unless you want to capture it.
			RedirectStandardOutput = false,
			RedirectStandardError = false
		};

		try
		{
			Process.Start(psi);
			Log("API process started (hidden).");
		}
		catch (Exception ex)
		{
			Log($"❌ Failed to start API process: {ex.Message}");
			throw;
		}
	}


	private async Task WaitForApiHealthAsync(int timeoutSeconds = 240)
	{
		using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };

		var endpoints = new[]
		{
		"http://localhost:5080/health/ready",
		"http://localhost:5080/health/live",
		"http://localhost:5080/health"
	};

		Log("Waiting for API to become healthy…");

		var start = DateTime.UtcNow;

		while (DateTime.UtcNow - start < TimeSpan.FromSeconds(timeoutSeconds))
		{
			foreach (var url in endpoints)
			{
				try
				{
					var resp = await client.GetAsync(url);

					// Treat 200 OK as completely ready
					if (resp.IsSuccessStatusCode)
					{
						Log($"  ✓ API healthy via {url}");
						return;
					}

					// Treat 503 Service Unavailable as "warming up"
					if (resp.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
					{
						Log($"  … API still warming up (503) via {url}");
						continue;
					}

					// Sometimes health endpoint returns JSON even if unhealthy.
					var body = await resp.Content.ReadAsStringAsync();

					// If it contains "Healthy": false or "status":"Unhealthy"
					// we treat it as "still booting" instead of failing.
					// If JSON explicitly indicates healthy, return immediately
					if (body.Contains("\"Healthy\":true", StringComparison.OrdinalIgnoreCase) ||
						body.Contains("\"status\":\"Healthy\"", StringComparison.OrdinalIgnoreCase))
					{
						Log($"  ✓ API healthy (JSON state) via {url}");
						return;
					}

					// If JSON indicates unhealthy, keep waiting
					if (body.Contains("\"Healthy\":false", StringComparison.OrdinalIgnoreCase) ||
						body.Contains("\"status\":\"Unhealthy\"", StringComparison.OrdinalIgnoreCase))
					{
						Log($"  … API not ready (JSON state) via {url}");
						continue;
					}

				}
				catch
				{
					// API didn't open a port yet — keep trying
				}
			}

			await Task.Delay(2000);
		}

		throw new Exception("API did not become healthy within the timeout window.");
	}


	private async Task RunShellAsync(string cmd, string args)
	{
		var (exitCode, output) = await RunShellWithOutputAsync(cmd, args);

		if (exitCode != 0)
			throw new Exception($"Command failed ({exitCode}): {cmd} {args}\n{output}");
	}

	private async Task<(int ExitCode, string Output)> RunShellWithOutputAsync(string cmd, string args)
	{
		var psi = new ProcessStartInfo
		{
			FileName = GetShell(),
			Arguments = GetShellArgs(cmd, args),
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			RedirectStandardInput = true,  // Add this to prevent stdin hanging
			CreateNoWindow = true
		};

		using var proc = Process.Start(psi)
			?? throw new Exception($"Failed to start: {cmd}");

		// Close stdin immediately to prevent waiting for input
		proc.StandardInput.Close();

		// Read both streams concurrently to avoid deadlock
		var outputTask = proc.StandardOutput.ReadToEndAsync();
		var errorTask = proc.StandardError.ReadToEndAsync();

		await Task.WhenAll(outputTask, errorTask);
		await proc.WaitForExitAsync();

		var fullOutput = outputTask.Result + errorTask.Result;

		if (!string.IsNullOrWhiteSpace(fullOutput))
			Log(fullOutput.Trim());

		return (proc.ExitCode, fullOutput);
	}

	private static string GetShell()
	{
		if (OperatingSystem.IsWindows())
			return "wsl.exe";

		return "/bin/bash";
	}

	private static string GetShellArgs(string cmd, string args)
	{
		if (OperatingSystem.IsWindows())
		{
			const string DistroName = "Ubuntu-24.04";
			// Redirect stdin to prevent hanging
			return $"-d {DistroName} -- bash -c \"{cmd} {args} < /dev/null\"";
		}

		return $"-c \"{cmd} {args}\"";
	}

	// Convert Windows path to WSL path
	// C:\Users\Joseph\.iim\docker-compose.yml → /mnt/c/Users/Joseph/.iim/docker-compose.yml

	private string ToWslPath(string path)
	{
		if (OperatingSystem.IsWindows())
		{
			if (string.IsNullOrEmpty(path)) return path;

			var p = path.Replace("\\", "/");

			if (p.Length > 1 && p[1] == ':')
			{
				char drive = char.ToLower(p[0]);
				return $"/mnt/{drive}{p.Substring(2)}";
			}

			return p;
		}

		// macOS → return normal host path
		return path;
	}

}