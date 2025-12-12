using System.ClientModel;
using System.ClientModel.Primitives;
using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting.AGUI.AspNetCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAGUI();

// 🟢 Enable full AI + middleware logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Trace); // you can drop to Debug later
builder.Logging.AddFilter("Microsoft.Agents.AI", LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.Agents.AI.AGUI", LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.Agents.AI.Hosting", LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.Agents.AI.FunctionInvokingChatClient", LogLevel.Trace);
builder.Logging.AddFilter("Microsoft.Extensions.AI.OpenAIChatClient", LogLevel.Trace);

builder.Services.AddCors(options =>
{
	options.AddPolicy("Cors", policy =>
	{
		policy.AllowAnyOrigin()
			.AllowAnyHeader()
			.AllowAnyMethod();
	});
});

var app = builder.Build();
app.UseCors("Cors");

var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();


// Local Foundry/FastAPI/ONNX server?
var endpoint = "http://127.0.0.1:52334/v1";
var modelName = "qwen2.5-14b-instruct-generic-cpu:4";

// 🟢 Chat client w/ long timeout for slow GPU inference
IChatClient chatClient = new ChatClient(
	model: modelName,
	credential: new ApiKeyCredential("local"),
	options: new OpenAIClientOptions
	{
		Endpoint = new Uri(endpoint),
		Transport = new HttpClientPipelineTransport(
			new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
	}
).AsIChatClient();



//AIAgent agent = chatClient.CreateAIAgent(
//	new ChatClientAgentOptions
//{
//Name = "AGUIAssistant",
//Instructions = "You are a helpful assistant. Use GetWeather if asked.",
//Description = "Local AG-UI agent with extended output limit.",

//ChatOptions = new ChatOptions
//{
//MaxOutputTokens = 4096,      // <-- THIS FIXES PREMATURE STOP
//Temperature = 0.7f,
//TopP = 0.9f,
//Tools = [
//				AIFunctionFactory.Create(GetWeather)   // <-- tools go HERE
//            ]
//}
//}
//);


// 🔥 Decorate the chat client so it can execute tools
//IChatClient toolClient = chatClient.AsBuilder()
//	.Use((inner, services) =>
//		new FunctionInvokingChatClient(inner, loggerFactory, services)) // <-- REQUIRED
//	.Build(app.Services);

// 🟢 NOW build the agent with tool support + max tokens
AIAgent agent = chatClient.CreateAIAgent(
	new ChatClientAgentOptions
	{
		Name = "AGUIAssistant",
		Instructions = "You are a helpful assistant.When asked about weather, ALWAYS call the function named 'GetWeather' with parameter 'city'. Available function: GetWeather(city: string) -> string",
		Description = "Local AG-UI agent with tool execution enabled.",

		ChatOptions = new ChatOptions
		{
			MaxOutputTokens = 4096,
			Temperature = 0.7f,
			TopP = 0.9f,
			ToolMode = ChatToolMode.Auto,                    // <-- strong hinting
			Tools = [
	AIFunctionFactory.Create(GetWeather)  // Uses DescriptionAttribute name
]


		}
	}
);



// 🔥 Agent now logs streaming, tool calls, termination causes, token limits
app.MapAGUI("/", agent);

app.Run();


[Description("Gets the current weather for a specific city.")]
static string GetWeather(
	[Description("The name of the city (e.g., 'Paris', 'New York')")] string city)
	=> $"It is sunny and 19°C in {city} today.";
