namespace ChatUI.Shared.Services;

public interface IApiSettings
{
	string BaseUrl { get; }
	string ChatPath { get; }
	string ReasonPath { get; }

	// HTTP endpoints (not used by AGUI, but kept for compatibility)
	string ChatEndpoint { get; }
	string ReasonEndpoint { get; }

	// WebSocket endpoints (AGUI REQUIREMENT)
	string ChatWs { get; }
	string ReasonWs { get; }

	TimeSpan Timeout { get; }
}


public class ApiSettings : IApiSettings
{
	// Base HTTP URL for your API
	public string BaseUrl { get; set; } = "http://localhost:5080";

	// The AGUI endpoint paths you already expose in IIM.Api
	public string ChatPath { get; set; } = "/ai/chat-ui/";
	public string ReasonPath { get; set; } = "/ai/reason-ui/";

	// Full HTTP endpoints (not used by AGUI client, but available)
	public string ChatEndpoint => BaseUrl.TrimEnd('/') + ChatPath;
	public string ReasonEndpoint => BaseUrl.TrimEnd('/') + ReasonPath;

	// *** REQUIRED: WebSocket endpoints for AGUI ***
	public string ChatWs => ToWebSocket(ChatEndpoint);
	public string ReasonWs => ToWebSocket(ReasonEndpoint);

	public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(5);

	private static string ToWebSocket(string httpUrl)
	{
		if (httpUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			return "wss://" + httpUrl.Substring("https://".Length);

		if (httpUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
			return "ws://" + httpUrl.Substring("http://".Length);

		// fallback
		return httpUrl.Replace("http", "ws");
	}
}

