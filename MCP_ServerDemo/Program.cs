using MCP_ServerDemo.DecisionMakingAgent;
using MCP_ServerDemo.GetWeatherForecast;
using MCP_ServerDemo.MCPTool;
using MCP_ServerDemo.RAG;
using Microsoft.OpenApi;
using Microsoft.SemanticKernel;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Logging.AddConsole(conOptions =>
{
    conOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

// Add RAG services
builder.Services.AddRAGServices(builder.Configuration);

// Add Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "My API",
        Version = "v1",
        Description = "Basic API with Swagger"
    });
});
builder.Services.AddHttpClient<GetWeatherResponse>()
    .ConfigurePrimaryHttpMessageHandler(() =>
    {
        return new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback =
                (message, cert, chain, errors) => true
        };
    });
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp",
        policy => policy.WithOrigins("http://localhost:3000")
                        .AllowAnyHeader()
                        .AllowAnyMethod());
});
var app = builder.Build();

app.UseCors("AllowReactApp");
var kernel = Kernel.CreateBuilder().Build();
kernel.ImportPluginFromType<MCPResponse>("MCPTools");
MCPResponse.SetServiceProvider(app.Services);
//// Pass kernel to MappedAgent
//MappedAgent.Init(kernel);

// Add Ollama as the LLM service
//builder1.Services.AddOllamaChatCompletion(
//    modelId: "llama3",
//    endpoint: new Uri("http://localhost:11434")
//);
//var kernel = builder1.Build();
MappedAgent.Init(kernel);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API v1");
        c.RoutePrefix = string.Empty; // Swagger UI at root (http://localhost:5000)
    });

    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
