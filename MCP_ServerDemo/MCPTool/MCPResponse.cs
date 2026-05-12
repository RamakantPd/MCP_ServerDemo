
using MCP_ServerDemo.GetWeatherForecast;
using Microsoft.SemanticKernel;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MCP_ServerDemo.MCPTool
{
    /// <summary>
    /// MCP Server tools providing system operations and API integrations.
    /// This class exposes tools to the MCP server for dynamic invocation.
    /// </summary>
    [McpServerToolType]
    public class MCPResponse
    {
        //private readonly IWeatherForecastService _weatherService;
        private readonly ILogger<MCPResponse> _logger;

        private static IServiceProvider? _serviceProvider;

        public static void SetServiceProvider(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }
        //public MCPResponse()IWeatherForecastService weatherService, ILogger<MCPResponse> logger)
        //{
        //    _weatherService = weatherService ?? throw new ArgumentNullException(nameof(weatherService));
        //    _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        //}

        [McpServerTool]
        [KernelFunction("get_weather_forecast")]
        [Description("Get List of WeatherForecast from external API")]
        public static async Task<string> GetWeatherForecast()
        {
            try
            {
                using var scope = _serviceProvider?.CreateScope();
                //var api = scope?.ServiceProvider.GetRequiredService<IWeatherForecastService>();
                var api = scope?.ServiceProvider.GetRequiredService<GetWeatherResponse>();

                if (api == null) return "Service provider not available.";
               // _logger.LogInformation("Executing GetWeatherForecast tool");
                //var result = await _weatherService.GetWeatherForecastDataAsync();
                var result = await api.GetWeatherForecastDataAsync();
                return $"Data from external API: {result}";
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "Error in GetWeatherForecast tool");
                throw;
            }
        }

        [McpServerTool]
        [KernelFunction("add_numbers")]
        [Description("Add two numbers")]
        public static Task<string> Addition(int a, int b)
        {
            //_logger.LogInformation("Executing Addition tool with values: {A} + {B}", a, b);
            return Task.FromResult($"Sum of two numbers is: {a + b}");
        }

        [McpServerTool]
        [KernelFunction("get_current_datetime")]
        [Description("Get current date and time")]
        public static Task<string> GetCurrentDateTime()
        {
            //_logger.LogInformation("Executing GetCurrentDateTime tool");
            return Task.FromResult($"Current date and time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        }
    }
}
