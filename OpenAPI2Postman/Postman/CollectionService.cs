using System.Text;
using System.Text.Json;
using OpenAPI2Postman.Postman.Models;

namespace OpenAPI2Postman.Postman;

internal static class CollectionService
{
    /// <summary>
    /// Renames a collection
    /// </summary>
    /// <param name="collectionId">The collection ID or UID</param>
    /// <param name="newName">The new name for the collection</param>
    /// <param name="apiKey">Postman API key</param>
    /// <returns>The updated collection</returns>
    internal static async Task<RenameCollectionResponse> RenameCollection(string collectionId, string newName, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(collectionId))
            throw new ArgumentException("Collection ID cannot be null or empty", nameof(collectionId));
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("New name cannot be null or empty", nameof(newName));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);

        var request = new RenameCollectionRequest
        {
            Collection = new CollectionInfo
            {
                Name = newName
            }
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            Encoding.UTF8,
            "application/json"
        );

        var response = await httpClient.PutAsync($"/collections/{collectionId}", content);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to rename collection: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var renameResponse = JsonSerializer.Deserialize<RenameCollectionResponse>(responseContent);

        if (renameResponse?.Collection == null)
        {
            throw new InvalidOperationException("Failed to deserialize rename collection response");
        }

        return renameResponse;
    }

    /// <summary>
    /// Deletes a collection by ID
    /// </summary>
    /// <param name="collectionId">The collection ID or UID to delete</param>
    /// <param name="apiKey">Postman API key</param>
    /// <returns>The deleted collection information</returns>
    internal static async Task<DeleteCollectionResponse> DeleteCollection(string collectionId, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(collectionId))
            throw new ArgumentException("Collection ID cannot be null or empty", nameof(collectionId));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);

        var response = await httpClient.DeleteAsync($"/collections/{collectionId}");

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to delete collection: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var deleteResponse = JsonSerializer.Deserialize<DeleteCollectionResponse>(responseContent);

        if (deleteResponse?.Collection == null)
        {
            throw new InvalidOperationException("Failed to deserialize delete collection response");
        }

        return deleteResponse;
    }

    /// <summary>
    /// Imports an OpenAPI/Swagger specification and creates a Postman collection
    /// </summary>
    /// <param name="openApiJson">The OpenAPI/Swagger JSON specification</param>
    /// <param name="apiKey">Postman API key</param>
    /// <param name="workspaceId">Optional workspace ID to create the collection in</param>
    /// <returns>The imported collection information</returns>
    internal static async Task<ImportOpenApiResponse> ImportFromOpenApi(
        string openApiJson,
        string apiKey,
        string? workspaceId = null)
    {
        if (string.IsNullOrWhiteSpace(openApiJson))
            throw new ArgumentException("OpenAPI JSON cannot be null or empty", nameof(openApiJson));

        var httpClient = PostmanHttpClientFactory.GetPostmanApiClient(apiKey);

        // Parse the OpenAPI JSON to an object
        var openApiSpec = JsonSerializer.Deserialize<object>(openApiJson);

        var request = new ImportOpenApiRequest
        {
            Type = "json",
            Input = openApiSpec
        };

        var content = new StringContent(
            JsonSerializer.Serialize(request),
            Encoding.UTF8,
            "application/json"
        );

        var url = "/import/openapi";
        if (!string.IsNullOrEmpty(workspaceId))
        {
            url += $"?workspace={Uri.EscapeDataString(workspaceId)}";
        }

        var response = await httpClient.PostAsync(url, content);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to import OpenAPI: {response.StatusCode} - {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var importResponse = JsonSerializer.Deserialize<ImportOpenApiResponse>(responseContent);

        if (importResponse?.Collections == null || importResponse.Collections.Count == 0)
        {
            throw new InvalidOperationException("Import succeeded but no collections were returned");
        }

        return importResponse;
    }
}
