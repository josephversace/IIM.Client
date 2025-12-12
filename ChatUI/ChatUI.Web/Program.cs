

using ChatUI.Shared.Extensions;
using ChatUI.Shared.Services;
using ChatUI.Shared.States;
using ChatUI.Web.Client.Services;
using ChatUI.Web.Components;
using ChatUI.Web.Services;
using IIM.Shared.Dtos;
using IIM.Shared.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;
using FormFactor = ChatUI.Web.Services.FormFactor;

var builder = WebApplication.CreateBuilder(args);

// ===========================================
// Required for shared Auth + SecureContent
// ===========================================
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<TokenAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
	sp.GetRequiredService<TokenAuthenticationStateProvider>());

builder.Services.AddTransient<AuthorizationMessageHandler>();
builder.Services.AddHttpClient("auth-api", client =>
{
	client.BaseAddress = new Uri("https://localhost:5247/"); // your API server
})
.AddHttpMessageHandler<AuthorizationMessageHandler>();

// ===========================================
builder.Services.AddRazorComponents()
	.AddInteractiveWebAssemblyComponents();

// Shared services + Http
builder.Services.AddSingleton<IFormFactor, FormFactor>();
builder.Services.AddChatUIAuth("https://localhost:5080"); // points to IIM.Api

builder.Services.AddScoped<WorkspaceEventBus>();


builder.Services.AddScoped<IApiSettings, ApiSettings>();
builder.Services.AddScoped<IModelApiClient, ModelApiClient>();

builder.Services.AddScoped<ApiClient>();

builder.Services.AddHttpClient();

builder.Services.AddScoped<ISeaweedTomlWriter, BlazorSeaweedTomlWriter>();

builder.Services.AddScoped(sp => new HttpClient
{
	BaseAddress = new Uri("http://localhost:5080/"), // client default
	Timeout = TimeSpan.FromMinutes(5)
});

builder.Services.AddAuthentication(options =>
{
	options.DefaultScheme = "Bearer";
});

builder.Services.AddAuthorization();  // 🔥 REQUIRED on server host

builder.Services.AddSingleton<IPrerequisiteService, StubPrerequisiteService>();
builder.Services.AddSingleton<IProvisioner, StubProvisioner>();
builder.Services.AddSingleton<IFoundryModelPreloader, StubFoundryModelPreloader>();


var app = builder.Build();

// DEV pipeline
if (app.Environment.IsDevelopment())
	app.UseWebAssemblyDebugging();
else
{
	app.UseExceptionHandler("/Error", createScopeForErrors: true);
	app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();


app.UseAuthentication();
app.UseAuthorization();


// ===========================================
// Router registration for Shared pages
// ===========================================
app.MapRazorComponents<App>()
	.AddInteractiveWebAssemblyRenderMode()
	.AddAdditionalAssemblies(
		typeof(ChatUI.Shared._Imports).Assembly,
		typeof(ChatUI.Web.Client._Imports).Assembly
	);

app.Run();
