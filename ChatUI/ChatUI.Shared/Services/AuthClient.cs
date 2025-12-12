// ChatUI.Shared/Services/AuthClient.cs
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using ChatUI.Shared.Services;
using IIM.Shared.Models.Core;
using LoginRequest = IIM.Shared.Models.LoginRequest;
using MfaLoginRequest = IIM.Shared.Models.MfaLoginRequest;
using IIM.Shared.Models;

namespace ChatUI.Shared.Services
{
	public class AuthClient
	{
		private readonly HttpClient _http;

		public AuthClient(HttpClient http)
		{
			_http = http;
		}

		// ------------------------------------------------------
		// LOGIN (primary)
		// ------------------------------------------------------
		public async Task<LoginResponse?> LoginAsync(LoginRequest req)
		{
			var response = await _http.PostAsJsonAsync("/api/auth/login", req);
			if (!response.IsSuccessStatusCode)
				return null;

			var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

			
			return result;
		}

		// ------------------------------------------------------
		// COMPLETE MFA LOGIN
		// ------------------------------------------------------
		public async Task<LoginResponse?> CompleteMfaAsync(MfaLoginRequest req)
		{
			var response = await _http.PostAsJsonAsync("/api/auth/login/mfa", req);
			if (!response.IsSuccessStatusCode)
				return null;

			var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

			return result;
		}

		// ------------------------------------------------------
		// MFA RECOVERY LOGIN (using recovery code)
		// ------------------------------------------------------
		public async Task<LoginResponse?> MfaRecoveryLogin(string userId, string recoveryCode, TokenAuthenticationStateProvider auth)
		{
			var payload = new
			{
				UserId = userId,
				RecoveryCode = recoveryCode
			};

			var response = await _http.PostAsJsonAsync("/api/auth/login/mfa/recovery", payload);
			if (!response.IsSuccessStatusCode)
				return null;

			var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

			if (!string.IsNullOrWhiteSpace(result?.Token))
			{
				await auth.SetToken(result.Token);
			}

			return result;
		}

		// ------------------------------------------------------
		// REGISTER
		// ------------------------------------------------------
		public async Task<bool> RegisterAsync(IIM.Shared.Models.RegisterRequest req)
		{
			var response = await _http.PostAsJsonAsync("/api/auth/register", req);
			return response.IsSuccessStatusCode;
		}

		// ------------------------------------------------------
		// FORGOT PASSWORD - SEND RESET LINK / TOKEN
		// ------------------------------------------------------
		public async Task<bool> SendPasswordResetAsync(string email)
		{
			var payload = new { Email = email };

			var response = await _http.PostAsJsonAsync("/api/auth/recover", payload);
			return response.IsSuccessStatusCode;
		}

		// ------------------------------------------------------
		// RESET PASSWORD (email + token + new password)
		// ------------------------------------------------------
		public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword)
		{
			var payload = new
			{
				Email = email,
				Token = token,
				Password = newPassword
			};

			var response = await _http.PostAsJsonAsync("/api/auth/reset", payload);
			return response.IsSuccessStatusCode;
		}

		// ------------------------------------------------------
		// GENERATE MFA RECOVERY CODES
		// ------------------------------------------------------
		public async Task<string[]?> GenerateRecoveryCodesAsync(string token)
		{
			var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/mfa/recovery-codes");
			request.Headers.Authorization =
				new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

			var result = await _http.SendAsync(request);
			return await result.Content.ReadFromJsonAsync<string[]>();
		}
	}
}
