namespace MCP_ServerDemo.GetWeatherForecast;

/// <summary>
/// Service for retrieving weather forecast data from external APIs.
/// Uses IHttpClientFactory for connection pooling and proper resource management.
/// </summary>
public class GetWeatherResponse //: IWeatherForecastService
{
    private readonly HttpClient _httpClient;
    //private readonly ILogger<GetWeatherResponse> _logger;
    private const string WeatherForecastUrl = "https://localhost:44398/WeatherForecast";
    private const int TimeoutSeconds = 10;

    public GetWeatherResponse(HttpClient httpClient)//ILogger<GetWeatherResponse> logger)
    {
        _httpClient = httpClient;
        //_logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        // Configure timeout for all requests
        _httpClient.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);
    }

    public async Task<string> GetWeatherForecastDataAsync()
    {
        try
        {
            //_logger.LogInformation("Fetching weather forecast from {Url}", WeatherForecastUrl);
            
            var response = await _httpClient.GetAsync(WeatherForecastUrl);
            response.EnsureSuccessStatusCode();
            
            var data = await response.Content.ReadAsStringAsync();
            //_logger.LogInformation("Successfully retrieved weather forecast data");
            
            return $"Weather Forecast Data:\n{data}";
        }
        catch (HttpRequestException ex)
        {
           // _logger.LogError(ex, "HTTP error while fetching weather forecast");
            return $"Error calling external API: {ex.Message}";
        }
        catch (TaskCanceledException ex)
        {
            //_logger.LogError(ex, "Timeout while fetching weather forecast");
            return $"API request timed out: {ex.Message}";
        }
        catch (Exception ex)
        {
            //_logger.LogError(ex, "Unexpected error while fetching weather forecast");
            return $"Error calling external API: {ex.Message}";
        }
    }
}
