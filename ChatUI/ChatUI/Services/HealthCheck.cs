using System.Net.Http;

namespace ChatUI.Services;

public static class HealthCheck
{
	public static async Task VerifyAsync(CancellationToken ct)
	{
		using var http = new HttpClient();

		await Wait("Qdrant", "http://localhost:6333/ready", http, ct);
		await Wait("SeaweedFS Filer", "http://localhost:8888", http, ct);
		await Wait("Docling", "http://localhost:5001/health", http, ct);
		// Postgres will be verified via connection in your DbInitializer
	}

	private static async Task Wait(string name, string url, HttpClient http, CancellationToken ct)
	{
		for (int i = 0; i < 40; i++)
		{
			try
			{
				var resp = await http.GetAsync(url, ct);
				if (resp.IsSuccessStatusCode)
					return;
			}
			catch { }

			await Task.Delay(500, ct);
		}

		throw new Exception($"Service {name} did not start at {url}");
	}
}
