using System.Net.Http;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.DependencyInjection;


namespace ChatUI.Shared.Services;

public class ApiService
{
	private readonly IHttpClientFactory _factory;
	public ApiService(IHttpClientFactory f) => _factory = f;

	public HttpClient Auth => _factory.CreateClient("auth-api");
}
