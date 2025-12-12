	using System.Net.Http.Json;
	using ChatUI.Shared.Services;
	using IIM.Shared.Models;

namespace ChatUI.Web.Client.Services
{


	public class BlazorAuthService : IAuthService
	{
		private readonly HttpClient _http;

		public BlazorAuthService(HttpClient http)
		{
			_http = http;
		}

		public async Task<AuthResult> LoginAsync(string email, string password)
		{
			var req = new LoginRequest { Email = email, Password = password };
			var resp = await _http.PostAsJsonAsync("/api/auth/bff/login", req);

			if (!resp.IsSuccessStatusCode)
				return new AuthResult(false, "Invalid credentials");

			var json = await resp.Content.ReadFromJsonAsync<LoginResponse>() ?? new LoginResponse();

			if (json.MfaRequired)
				return new AuthResult(false, null, true, json.UserId);

			return new AuthResult(true, null);
		}

		public async Task LogoutAsync()
		{
			await _http.PostAsync("/api/auth/bff/logout", null);
		}

		public Task<bool> IsAuthenticatedAsync()
			=> Task.FromResult(true); // Cookie auth is server-managed

		public Task<string?> GetCurrentUserEmailAsync()
			=> Task.FromResult<string?>(null); // Requires optional endpoint `/me` (can add)
	

	public Task StoreTokenAsync(string token)
	=> Task.CompletedTask;

		public async Task<AuthResult> LoginMfaAsync(string userId, string code)
		{
			var resp = await _http.PostAsJsonAsync("/api/auth/bff/login/mfa", new { userId, code });
			if (!resp.IsSuccessStatusCode)
				return new AuthResult(false, "Invalid MFA code");

			return new AuthResult(true, null);
		}


	}
}