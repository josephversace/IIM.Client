using System;
using System.Collections.Generic;
using System.Text;
	using System.Net.Http.Json;
	using ChatUI.Shared.Services;
	using IIM.Shared.Models;


namespace ChatUI.Services
{


	public class MauiAuthService : IAuthService
	{
		private readonly HttpClient _http;

		public MauiAuthService(HttpClient http)
		{
			_http = http;
		}

		public async Task<AuthResult> LoginAsync(string email, string password)
		{
			var req = new LoginRequest { Email = email, Password = password };
			var resp = await _http.PostAsJsonAsync("/api/auth/login", req);

			if (!resp.IsSuccessStatusCode)
				return new AuthResult(false, "Invalid credentials");

			var json = await resp.Content.ReadFromJsonAsync<LoginResponse>() ?? new LoginResponse();

			if (json.MfaRequired)
				return new AuthResult(false, null, true, json.UserId);

			if (json.Token is null)
				return new AuthResult(false, "Token missing from server");

			await SecureStorage.Default.SetAsync("jwt", json.Token);

			return new AuthResult(true, null);
		}

		public async Task LogoutAsync()
		{
			SecureStorage.Default.Remove("jwt");
			await Task.CompletedTask;
		}

		public async Task<bool> IsAuthenticatedAsync()
		{
			var token = await SecureStorage.Default.GetAsync("jwt");
			return !string.IsNullOrWhiteSpace(token);
		}

		public async Task<string?> GetCurrentUserEmailAsync()
		{
			// Optional: decode JWT for email
			var token = await SecureStorage.Default.GetAsync("jwt");
			return token;
		}

		public async Task<AuthResult> LoginMfaAsync(string userId, string code)
		{
			var resp = await _http.PostAsJsonAsync("/api/auth/login/mfa", new { userId, code });

			if (!resp.IsSuccessStatusCode)
				return new AuthResult(false, "Invalid MFA code");

			var data = await resp.Content.ReadFromJsonAsync<LoginResponse>();

			if (data?.Token != null)
				await StoreTokenAsync(data.Token);

			return new AuthResult(true, null);
		}

		public async Task StoreTokenAsync(string token)
		{
			await SecureStorage.Default.SetAsync("jwt", token);
		}

	}

}
