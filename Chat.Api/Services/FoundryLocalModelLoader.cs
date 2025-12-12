using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;

namespace Chat.Api.Services
{
	public static class FoundryLocalModelLoader
	{
		private const string Endpoint = "http://127.0.0.1:59914";

		public static async Task RunAsync()
		{
			Console.WriteLine("🔌 Connecting to Foundry Local...");

			using var http = new HttpClient { BaseAddress = new Uri(Endpoint) };

			// -------------------------------------------------------
			// 1. List ALL runtime models
			// -------------------------------------------------------
			Console.WriteLine("\n📦 Listing runtime models (/v1/models)...");

			var modelsJson = await http.GetStringAsync("/v1/models");
			var parsed = JsonDocument.Parse(modelsJson);

			var modelIds = parsed.RootElement
				.GetProperty("data")
				.EnumerateArray()
				.Select(m => m.GetProperty("id").GetString())
				.ToList();

			Console.WriteLine("\n✔ Runtime Models Found:");
			foreach (var m in modelIds)
			{
				Console.WriteLine(" • " + m);
			}

			// choose a model
			string model = modelIds.FirstOrDefault(m => m.Contains("Phi-4"))
				?? modelIds.First();

			Console.WriteLine($"\n🎯 Selected Model: {model}");

			// -------------------------------------------------------
			// 2. Run a simple chat request
			// -------------------------------------------------------
			Console.WriteLine("\n💬 Sending test chat request...");

			var requestBody = new
			{
				model = model,
				messages = new[]
				{
					new { role = "user", content = "Say hello!" }
				}
			};

			var response = await http.PostAsJsonAsync("/v1/chat/completions", requestBody);
			if (!response.IsSuccessStatusCode)
			{
				Console.WriteLine($"❌ Error: {response.StatusCode}");
				var errorText = await response.Content.ReadAsStringAsync();
				Console.WriteLine(errorText);
				return;
			}

			var json = await response.Content.ReadAsStringAsync();
			var resultDoc = JsonDocument.Parse(json);

			// Extract the assistant reply
			var assistantMessage = resultDoc.RootElement
				.GetProperty("choices")[0]
				.GetProperty("message")
				.GetProperty("content")
				.GetString();

			Console.WriteLine("\n📝 Model Response:");
			Console.WriteLine(assistantMessage);
		}
	}
}