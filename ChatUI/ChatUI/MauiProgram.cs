using ChatUI.Services;
using ChatUI.Shared.Extensions;
using ChatUI.Shared.Services;
using ChatUI.Shared.States;
using ChatUI.Shared.Validators;
using CommunityToolkit.Maui;
using FluentValidation;
using FluentValidation.Validators;
using IIM.Shared.Dtos;
using IIM.Shared.Interfaces;
using IIM.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace ChatUI
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

			builder.UseMauiCommunityToolkit();

			// Add device-specific services used by the ChatUI.Shared project
			builder.Services.AddSingleton<IFormFactor, FormFactor>();

			builder.Services.AddScoped<IInstallerService, InstallerService>();
			builder.Services.AddScoped<IAppSettingsBuilder, AppSettingsBuilder>();
			builder.Services.AddScoped<IDockerComposeBuilder, DockerComposeBuilder>();
			builder.Services.AddScoped<ISeaweedTomlWriter, SeaweedTomlWriter>();
			builder.Services.AddScoped<SecretsService, SecretsService>();

			builder.Services.AddSingleton<IValidator<AdminAccountModel>, AdminAccountModelValidator>();

			builder.Services.AddSingleton<WorkspaceEventBus>();


			builder.Services.AddSingleton<ISystemCheckService, SystemCheckService>();
			builder.Services.AddSingleton<IFoundryModelPreloader, FoundryModelPreloader>();


			builder.Services.AddScoped<IModelApiClient, ModelApiClient>();

			builder.Services.AddScoped<IFilePickerService, MauiFilePickerService>();

			builder.Services.AddChatUIAuth("https://localhost:5080");

			builder.Services.AddAuthorizationCore();

			builder.Services.AddScoped<IApiSettings, ApiSettings>();

			builder.Services.AddScoped<ApiClient>();

			builder.Services.AddTransient<JwtMessageHandler>();

			builder.Services.AddHttpClient<IAuthService, MauiAuthService>(client =>
			{
				client.BaseAddress = new Uri("http://localhost:5080");
			})
			.AddHttpMessageHandler<JwtMessageHandler>();


			// Register concrete type first, then map the abstraction to it
			builder.Services.AddScoped<TokenAuthenticationStateProvider>();
			builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
				sp.GetRequiredService<TokenAuthenticationStateProvider>());

			builder.Services.AddCascadingAuthenticationState();



			builder.Services.AddSingleton<FileHashService>();

			builder.Services.AddScoped(sp => new HttpClient
			{
				BaseAddress = new Uri("http://localhost:5080/"),
				Timeout = TimeSpan.FromMinutes(5)
			});

			builder.Services.AddHttpClient<ApiClient>(client =>
			{
				client.BaseAddress = new Uri("http://localhost:5080");
			})
			.AddHttpMessageHandler<JwtMessageHandler>();

			builder.Services.AddSingleton<IPrerequisiteService>(_ => PrerequisiteFactory.Create());

			builder.Services.AddSingleton<IProvisioner>(_ => ProvisionerFactory.Create());



			builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
        
#endif

            return builder.Build();
        }
    }
}
