namespace MCP_ServerDemo.GetWeatherForecast;

/// <summary>
/// Interface for weather forecast service abstraction
/// </summary>
public interface IWeatherForecastService
{
    /// <summary>
    /// Retrieves weather forecast data from the external API
    /// </summary>
    /// <returns>Formatted weather forecast data</returns>
    Task<string> GetWeatherForecastDataAsync();
}
