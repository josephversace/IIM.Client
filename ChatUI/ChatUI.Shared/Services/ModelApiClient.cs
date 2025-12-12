using System.Net.Http.Json;
using IIM.Shared.Dtos;
using Microsoft.AspNetCore.Components.Authorization;

namespace ChatUI.Shared.Services
{
	public class ModelApiClient : IModelApiClient
	{
		private readonly HttpClient _http;
		private readonly AuthenticationStateProvider _auth;

		public ModelApiClient(HttpClient http, AuthenticationStateProvider auth)
		{
			_http = http;
			_auth = auth;
		}

		private async Task AddAuth()
		{
			var state = await _auth.GetAuthenticationStateAsync();
			var token = state.User?.FindFirst("access_token")?.Value;

			if (!string.IsNullOrWhiteSpace(token))
			{
				_http.DefaultRequestHeaders.Authorization =
					new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
			}
		}

		// ---------------- TEMPLATES ----------------

		public async Task<List<ModelTemplateDto>> GetSystemTemplatesAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<List<ModelTemplateDto>>(
				"/api/modelRegistry/templates/system"
			) ?? new();
		}

		public async Task<ModelTemplateDto?> GetActiveTemplateAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<ModelTemplateDto>(
				"/api/modelRegistry/templates/active"
			);
		}

		public async Task<bool> ApplyTemplateAsync(ModelTemplateDto template)
		{
			await AddAuth();
			var res = await _http.PostAsJsonAsync("/api/modelRegistry/templates/apply", template);
			return res.IsSuccessStatusCode;
		}

		// ---------------- FOUNDRY ----------------

		public async Task<List<FoundryModelDto>> GetFoundryAvailableAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<List<FoundryModelDto>>(
				"/api/modelRegistry/foundry/available"
			) ?? new();
		}

		public async Task<List<FoundryModelDto>> GetFoundryCachedAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<List<FoundryModelDto>>(
				"/api/modelRegistry/foundry/cached"
			) ?? new();
		}

		public async Task<List<FoundryModelDto>> GetFoundryLoadedAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<List<FoundryModelDto>>(
				"/api/modelRegistry/foundry/loaded"
			) ?? new();
		}

		public async Task<List<FoundryModelDto>> GetFoundryAllAsync()
		{
			await AddAuth();
			return await _http.GetFromJsonAsync<List<FoundryModelDto>>(
				"/api/modelRegistry/foundry/all"
			) ?? new();
		}

		public async Task<bool> LoadFoundryModelAsync(string id, string? ep = null, int? ttl = null)
		{
			await AddAuth();

			var url = $"/api/modelRegistry/foundry/load/{Uri.EscapeDataString(id)}";
			var q = new List<string>();

			if (!string.IsNullOrEmpty(ep))
				q.Add($"ep={Uri.EscapeDataString(ep)}");
			if (ttl != null)
				q.Add($"ttl={ttl}");

			if (q.Count > 0)
				url += "?" + string.Join("&", q);

			var res = await _http.PostAsync(url, null);
			return res.IsSuccessStatusCode;
		}

		public async Task<bool> UnloadFoundryModelAsync(string id, bool force = false)
		{
			await AddAuth();

			var url = $"/api/modelRegistry/foundry/unload/{Uri.EscapeDataString(id)}";

			if (force)
				url += "?force=true";

			var res = await _http.PostAsync(url, null);
			return res.IsSuccessStatusCode;
		}

		// ---------------- LOCAL MODELS ----------------

		public async Task<List<LocalModelInfoDto>> GetLocalModelsAsync(string slot)
		{
			await AddAuth();

			return await _http.GetFromJsonAsync<List<LocalModelInfoDto>>(
				$"/api/modelRegistry/local/{slot}"
			) ?? new();
		}

		public async Task<LocalModelInfoDto?> UploadLocalModelAsync(
			string slot,
			string name,
			Stream zipStream,
			string contentType)
		{
			await AddAuth();

			var content = new MultipartFormDataContent();
			var streamContent = new StreamContent(zipStream);
			streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

			content.Add(streamContent, "file", name + ".zip");

			var res = await _http.PostAsync(
				$"/api/modelRegistry/local/upload/{slot}/{name}",
				content
			);

			if (!res.IsSuccessStatusCode)
				return null;

			return await res.Content.ReadFromJsonAsync<LocalModelInfoDto>();
		}
	}
}
