using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;

namespace ChatUI.Shared.Services;

public class AuthorizationMessageHandler : DelegatingHandler
{
	private readonly AuthenticationStateProvider _authStateProvider;

	public AuthorizationMessageHandler(AuthenticationStateProvider authStateProvider)
	{
		_authStateProvider = authStateProvider;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
	{
		var authState = await _authStateProvider.GetAuthenticationStateAsync();
		var user = authState.User;

		if (user.Identity?.IsAuthenticated == true)
		{
			var token = user.Claims.FirstOrDefault(c => c.Type == "access_token")?.Value
				?? user.Claims.FirstOrDefault(c => c.Type == "jwt")?.Value
				?? null;

			if (!string.IsNullOrWhiteSpace(token))
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		}

		return await base.SendAsync(request, ct);
	}
}
