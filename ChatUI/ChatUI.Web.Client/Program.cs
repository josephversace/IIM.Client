using ChatUI.Shared.Extensions;
using ChatUI.Shared.Services;
using ChatUI.Shared.States;
using ChatUI.Web.Client.Services;
using IIM.Shared.Dtos;
using IIM.Shared.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.AGUI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;


var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Add device-specific services used by the ChatUI.Shared project
builder.Services.AddSingleton<IFormFactor, ChatUI.Web.Client.Services.FormFactor>();

builder.Services.AddScoped<IModelApiClient, ModelApiClient>();


builder.Services.AddChatUIAuth("https://localhost:5080");

builder.Services.AddSingleton<WorkspaceEventBus>();

builder.Services.AddScoped<ISeaweedTomlWriter, BlazorSeaweedTomlWriter>();


builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<IApiSettings, ApiSettings>();

builder.Services.AddScoped<ApiClient>();


builder.Services.AddScoped<IAuthService, BlazorAuthService>();
// Register concrete type first, then map the abstraction to it
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorizationCore();




builder.Services.AddSingleton<FileHashService>();

builder.Services.AddScoped(sp => new HttpClient
{
	BaseAddress = new Uri("http://localhost:5080/"),
	Timeout = TimeSpan.FromMinutes(5)
});

builder.Services.AddSingleton<IPrerequisiteService, StubPrerequisiteService>();
builder.Services.AddSingleton<IProvisioner, StubProvisioner>();
builder.Services.AddSingleton<IFoundryModelPreloader, StubFoundryModelPreloader>();


await builder.Build().RunAsync();