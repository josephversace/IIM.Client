using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using ChatUI.Shared.Services;
using IIM.Shared.Models;

namespace ChatUI.Services
{
	public class FoundryModelPreloader : IFoundryModelPreloader
	{
		private readonly Action<string>? _progress;

		public FoundryModelPreloader(Action<string>? progress = null)
		{
			_progress = progress;
		}

		public async Task PreloadModels(string tier)
		{
			_progress?.Invoke("Checking Foundry service...");

			if (!await IsServiceRunningAsync())
			{
				await StartServiceAsync();
				await Task.Delay(1000);
			}

			_progress?.Invoke("Checking available models...");
			var catalog = await GetAvailableModelIdsAsync();
			var cached = await GetCachedModelIdsAsync();

			string[] desired = tier switch
			{
				"micro" => new[] { "Phi-3-mini-4k-instruct-generic-gpu:1" },
				"mini" => new[] {
					"qwen2.5-14b-instruct-generic-gpu:4",
					"Phi-4-mini-reasoning-generic-gpu:3",
					"qwen2.5-coder-1.5b-instruct-generic-gpu:4"
				},
				"small" => new[] {
					"Phi-4-generic-gpu:1",
					"deepseek-r1-distill-qwen-14b-generic-gpu:3",
					"qwen2.5-coder-7b-instruct-generic-gpu:4"
				},
				_ => Array.Empty<string>()
			};

			foreach (var id in desired)
			{
				if (!catalog.Contains(id))
				{
					_progress?.Invoke($"Warning: {id} not available in Foundry catalog");
					continue;
				}

				if (!cached.Contains(id))
				{
					_progress?.Invoke($"Downloading {id}...");
					var downloaded = await DownloadModelAsync(id);
					if (!downloaded)
						continue;
				}

				//_progress?.Invoke($"Loading {id}...");
				//await LoadModelAsync(id);
			}

			_progress?.Invoke("Model preload complete.");
		}

		public async Task<bool> IsServiceRunningAsync()
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = "service status",
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			};

			using var proc = new Process { StartInfo = psi };

			try
			{
				proc.Start();
			}
			catch
			{
				return false;
			}

			string output = await proc.StandardOutput.ReadToEndAsync();
			await proc.WaitForExitAsync();

			if (string.IsNullOrWhiteSpace(output))
				return false;

			return !output.Contains("not running", StringComparison.OrdinalIgnoreCase);
		}

		public async Task<bool> StartServiceAsync()
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = "service start",
				UseShellExecute = false,
				RedirectStandardOutput = false,
				RedirectStandardError = false,
				CreateNoWindow = true
			};

			try
			{
				var proc = Process.Start(psi);
				if (proc == null)
					return false;
			}
			catch
			{
				return false;
			}

			await Task.Delay(75);
			return true;
		}

		private async Task<HashSet<string>> GetAvailableModelIdsAsync()
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = "model ls",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};

			using var proc = Process.Start(psi);
			if (proc == null)
				return new HashSet<string>();

			string output = await proc.StandardOutput.ReadToEndAsync();
			await proc.WaitForExitAsync();

			var modelIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (var line in output.Split('\n'))
			{
				var trimmed = line.Trim();

				if (string.IsNullOrEmpty(trimmed) ||
					trimmed.StartsWith("Alias") ||
					trimmed.StartsWith("---"))
					continue;

				var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

				foreach (var part in parts)
				{
					if (part.Contains(':') && part.Length > 2 && char.IsDigit(part[^1]))
					{
						modelIds.Add(part);
					}
				}
			}

			return modelIds;
		}

		private async Task<HashSet<string>> GetCachedModelIdsAsync()
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = "cache ls",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};

			using var proc = Process.Start(psi);
			if (proc == null)
				return new HashSet<string>();

			string output = await proc.StandardOutput.ReadToEndAsync();
			await proc.WaitForExitAsync();

			var modelIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			foreach (var line in output.Split('\n'))
			{
				var trimmed = line.Trim();

				if (string.IsNullOrEmpty(trimmed) ||
					trimmed.StartsWith("Models cached") ||
					trimmed.StartsWith("Alias"))
					continue;

				var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

				if (parts.Length >= 2)
				{
					var lastPart = parts[^1];
					if (lastPart.Contains(':') && lastPart != "onnx")
					{
						modelIds.Add(lastPart);
					}
				}
			}

			return modelIds;
		}

		private async Task<bool> DownloadModelAsync(string id)
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = $"model download \"{id}\"",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};

			using var proc = Process.Start(psi);
			if (proc == null)
				return false;

			await proc.StandardOutput.ReadToEndAsync();
			string error = await proc.StandardError.ReadToEndAsync();
			await proc.WaitForExitAsync();

			if (proc.ExitCode != 0)
			{
				_progress?.Invoke($"Failed to download {id}: {error}");
				return false;
			}

			return true;
		}

		private async Task<bool> LoadModelAsync(string id)
		{
			var psi = new ProcessStartInfo
			{
				FileName = "foundry",
				Arguments = $"model load \"{id}\"",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};

			using var proc = Process.Start(psi);
			if (proc == null)
				return false;

			await proc.StandardOutput.ReadToEndAsync();
			await proc.WaitForExitAsync();

			return proc.ExitCode == 0;
		}
	}
}