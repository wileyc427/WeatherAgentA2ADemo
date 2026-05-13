namespace WeatherOrchestrator.Tests.Helpers;

public class MockHttpClientFactory(HttpMessageHandler messageHandler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name)
        => new(messageHandler, disposeHandler: false);
}
