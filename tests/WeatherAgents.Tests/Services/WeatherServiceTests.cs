using WeatherAgents.Services;

namespace WeatherAgents.Tests.Services;

public class WeatherServiceTests
{
    private readonly WeatherService _sut = new();

    [Fact]
    public void GetWeather_NullPrompt_DefaultsToRosslynVA()
    {
        var result = _sut.GetWeather(null);
        Assert.Equal("Rosslyn, VA", result.Location);
    }

    [Fact]
    public void GetWeather_EmptyPrompt_DefaultsToRosslynVA()
    {
        var result = _sut.GetWeather("");
        Assert.Equal("Rosslyn, VA", result.Location);
    }

    [Fact]
    public void GetWeather_PromptContainsKnownLocation_ReturnsMatchedLocation()
    {
        var result = _sut.GetWeather("What is the weather in Seattle?");
        Assert.Equal("Seattle", result.Location);
    }

    [Fact]
    public void GetWeather_LocationMatchIsCaseInsensitive()
    {
        var result = _sut.GetWeather("weather in SEATTLE please");
        Assert.Equal("Seattle", result.Location);
    }

    [Fact]
    public void GetWeather_AlwaysReturnsHardcodedConditionAndTemperature()
    {
        var result = _sut.GetWeather(null);
        Assert.Equal("Partly Cloudy", result.Condition);
        Assert.Equal(68, result.TemperatureF);
        Assert.Equal(55, result.Humidity);
        Assert.Equal("NW 10 mph", result.Wind);
    }
}
