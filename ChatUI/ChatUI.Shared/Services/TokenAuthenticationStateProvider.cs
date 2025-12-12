using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace ChatUI.Shared.Services;

public class TokenAuthenticationStateProvider : AuthenticationStateProvider
{
	private readonly IJSRuntime _js;
	private const string TOKEN_KEY = "auth_token";

	private string? _token;
	private bool _jsAvailable = false;
	private bool _jsChecked = false;

	public TokenAuthenticationStateProvider(IJSRuntime js)
	{
		_js = js;
	}

	public override async Task<AuthenticationState> GetAuthenticationStateAsync()
	{
		// 1. Check if JS is available yet (SSR prerendering = false)
		await EnsureJsAvailable();

		// 2. If no JS → return anonymous state (SSR prerendering)
		if (!_jsAvailable)
			return Anonymous();

		// 3. Load token from localStorage only after hydration
		if (_token is null)
		{
			try
			{
				_token = await _js.InvokeAsync<string?>("localStorage.getItem", TOKEN_KEY);
			}
			catch
			{
				return Anonymous();
			}
		}

		if (string.IsNullOrWhiteSpace(_token))
			return Anonymous();

		return Authenticated(_token);
	}

	// -----------------------------------------------------
	// LOGIN
	// -----------------------------------------------------
	public async Task SetToken(string token)
	{
		_token = token;

		await EnsureJsAvailable();
		if (_jsAvailable)
			await _js.InvokeVoidAsync("localStorage.setItem", TOKEN_KEY, token);

		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}

	// -----------------------------------------------------
	// LOGOUT
	// -----------------------------------------------------
	public async Task ClearToken()
	{
		_token = null;

		await EnsureJsAvailable();
		if (_jsAvailable)
			await _js.InvokeVoidAsync("localStorage.removeItem", TOKEN_KEY);

		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}

	// -----------------------------------------------------
	// JS Availability Check
	// -----------------------------------------------------
	private async Task EnsureJsAvailable()
	{
		if (_jsChecked)
			return;

		try
		{
			// Very cheap no-op to check if JS is callable
			await _js.InvokeVoidAsync("eval", "true");
			_jsAvailable = true;
		}
		catch
		{
			_jsAvailable = false;
		}

		_jsChecked = true;
	}

	// -----------------------------------------------------
	// Helpers
	// -----------------------------------------------------
	private AuthenticationState Anonymous()
		=> new(new ClaimsPrincipal(new ClaimsIdentity()));

	private AuthenticationState Authenticated(string jwt)
		=> new(new ClaimsPrincipal(JwtClaims(jwt)));

	private ClaimsIdentity JwtClaims(string jwt)
	{
		var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
		var token = handler.ReadJwtToken(jwt);
		return new ClaimsIdentity(token.Claims, "jwt");
	}
}
