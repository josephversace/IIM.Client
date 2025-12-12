using ChatUI.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace ChatUI.Shared.Extensions;

public static class AddChatUIAuthExtension
{
	public static IServiceCollection AddChatUIAuth(
		this IServiceCollection services,
		string apiBaseUrl)
	{
		services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

		services.AddScoped<AuthenticationStateProvider, TokenAuthenticationStateProvider>();

		services.AddScoped<AuthClient>();

		services.AddAuthorizationCore();

		return services;
	}
}
