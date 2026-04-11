using System.Net.Http.Headers;

namespace OpenAPI2Postman;

internal static class PostmanHttpClientFactory
{
    private static readonly HttpClient PostmanApiClient = new()
    {
        BaseAddress = new Uri(PostmanConstants.PostmanApiBaseUrl)
    };

    private static readonly HttpClient TransformerApiClient = new()
    {
        BaseAddress = new Uri(PostmanConstants.TransformerApiBaseUrl)
    };

    internal static HttpClient GetPostmanApiClient(string apiKey)
    {
        PostmanApiClient.DefaultRequestHeaders.Clear();
        PostmanApiClient.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        return PostmanApiClient;
    }

    internal static HttpClient GetTransformerApiClient()
    {
        return TransformerApiClient;
    }
}
