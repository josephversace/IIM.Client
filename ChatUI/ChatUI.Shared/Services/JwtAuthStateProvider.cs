using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Net.Http.Headers;

namespace ChatUI.Shared.Services;

public class JwtAuthStateProvider : AuthenticationStateProvider
{
	private readonly HttpClient _http;
	private readonly IJSRuntime _js;
	private const string StorageKey = "authToken";

	public JwtAuthStateProvider(HttpClient http, IJSRuntime js)
	{
		_http = http;
		_js = js;
	}

	public override async Task<AuthenticationState> GetAuthenticationStateAsync()
	{
		var token = await _js.InvokeAsync<string>("localStorage.getItem", StorageKey);

		if (string.IsNullOrWhiteSpace(token))
			return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

		// Parse JWT
		var handler = new JwtSecurityTokenHandler();
		var jwt = handler.ReadJwtToken(token);

		// If expired → kill it automatically
		if (jwt.ValidTo < DateTime.UtcNow)
		{
			await LogoutAsync();
			return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
		}

		// Attach token to outgoing requests
		_http.DefaultRequestHeaders.Authorization =
			new AuthenticationHeaderValue("Bearer", token);

		var identity = new ClaimsIdentity(jwt.Claims, "jwt");
		return new AuthenticationState(new ClaimsPrincipal(identity));
	}

	public async Task LoginAsync(string token)
	{
		await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, token);
		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}

	public async Task LogoutAsync()
	{
		await _js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
		_http.DefaultRequestHeaders.Authorization = null;
		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}
}
