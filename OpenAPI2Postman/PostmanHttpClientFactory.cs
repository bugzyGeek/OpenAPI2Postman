namespace OpenAPI2Postman;

internal static class PostmanHttpClientFactory
{
    private static readonly SocketsHttpHandler PostmanApiHandler = new();

    private static readonly HttpClient TransformerApiClient = new()
    {
        BaseAddress = new Uri(PostmanConstants.TransformerApiBaseUrl)
    };

    internal static HttpClient GetPostmanApiClient(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("Postman API key cannot be null or empty", nameof(apiKey));

        var client = new HttpClient(PostmanApiHandler, disposeHandler: false)
        {
            BaseAddress = new Uri(PostmanConstants.PostmanApiBaseUrl)
        };

        client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        return client;
    }

    internal static HttpClient GetTransformerApiClient()
    {
        return TransformerApiClient;
    }
}
