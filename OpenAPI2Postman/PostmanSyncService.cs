using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace OpenAPI2Postman;

public static class PostmanSyncService
{
    private const string PostmanApiBaseUrl = "https://api.getpostman.com";
    private const string CacheFileName = "swagger-cache.json";
    private static readonly HttpClient HttpClient = new();

    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection with intelligent caching
    /// </summary>
    /// <param name="collectionName">Name of the Postman collection</param>
    /// <param name="postmanApiKey">Postman API key for authentication</param>
    /// <param name="services">Service provider to retrieve ISwaggerProvider</param>
    public static async Task SyncSwaggerToPostmanAsync(this IServiceProvider services, string collectionName, string postmanApiKey)
    {
        if (string.IsNullOrWhiteSpace(collectionName))
            throw new ArgumentException("Collection name cannot be null or empty", nameof(collectionName));
        if (string.IsNullOrWhiteSpace(postmanApiKey))
            throw new ArgumentException("Postman API key cannot be null or empty", nameof(postmanApiKey));
        if (services == null)
            throw new ArgumentNullException(nameof(services));

        try
        {
            Console.WriteLine("Starting Swagger to Postman synchronization...");

            // Step 1: Retrieve Swagger JSON
            Console.WriteLine("Retrieving Swagger/OpenAPI specification...");
            var swaggerJson = await RetrieveSwaggerJsonAsync(services);
            Console.WriteLine($"Successfully retrieved Swagger specification ({swaggerJson.Length} characters)");

            // Step 2: Check cache
            Console.WriteLine("Checking local cache...");
            var cachedSwaggerJson = await LoadCachedSwaggerAsync();

            if (!string.IsNullOrEmpty(cachedSwaggerJson) && cachedSwaggerJson == swaggerJson)
            {
                Console.WriteLine("Swagger specification unchanged. Skipping Postman sync.");
                return;
            }

            Console.WriteLine("Swagger specification has changed or no cache found. Proceeding with sync...");

            // Step 3: Transform Swagger to Postman Collection
            Console.WriteLine("Transforming Swagger to Postman Collection format...");
            var postmanCollection = await TransformSwaggerToPostmanAsync(swaggerJson);
            Console.WriteLine("Transformation completed successfully");

            // Step 4: Setup HTTP client with Postman API key
            HttpClient.DefaultRequestHeaders.Clear();
            HttpClient.DefaultRequestHeaders.Add("X-Api-Key", postmanApiKey);

            // Step 5: Check if collection exists
            Console.WriteLine($"Checking if collection '{collectionName}' exists in Postman...");
            var existingCollectionId = await GetCollectionIdByNameAsync(collectionName);

            if (existingCollectionId != null)
            {
                // Update existing collection
                Console.WriteLine($"Collection found (ID: {existingCollectionId}). Updating...");
                await UpdateCollectionAsync(existingCollectionId, postmanCollection);
                Console.WriteLine("Collection updated successfully");
            }
            else
            {
                // Create new collection
                Console.WriteLine("Collection not found. Creating new collection...");
                await CreateCollectionAsync(collectionName, postmanCollection);
                Console.WriteLine("Collection created successfully");
            }

            // Step 6: Update cache
            Console.WriteLine("Updating local cache...");
            await SaveCachedSwaggerAsync(swaggerJson);
            Console.WriteLine("Cache updated successfully");

            Console.WriteLine("Synchronization completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during synchronization: {ex.Message}");
            throw;
        }
    }

    private static async Task<string> RetrieveSwaggerJsonAsync(IServiceProvider services)
    {
        try
        {
            var swaggerProvider = services.GetRequiredService<ISwaggerProvider>();
            var swaggerDoc = swaggerProvider.GetSwagger("v1");
            
            var options = new JsonSerializerOptions
            {
                WriteIndented = false,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };
            
            var swaggerJson = JsonSerializer.Serialize(swaggerDoc, options);
            return swaggerJson;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to retrieve Swagger specification: {ex.Message}");
            throw new InvalidOperationException("Unable to retrieve Swagger/OpenAPI specification. Ensure ISwaggerProvider is registered in services.", ex);
        }
    }

    private static async Task<string> TransformSwaggerToPostmanAsync(string swaggerJson)
    {
        try
        {
            // Use Postman's Transformer API to convert OpenAPI to Postman Collection
            // https://www.postman.com/postman/workspace/postman-public-workspace/documentation/12959542-00963d9a-6158-4e7c-b3df-3b9b1a90d816

            var transformerUrl = "https://api.postman.com/transformer/openapi/collection";

            var requestPayload = new
            {
                type = "string",
                data = swaggerJson
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestPayload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await HttpClient.PostAsync(transformerUrl, content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Transformer API failed with status {response.StatusCode}: {errorContent}");
            }

            var transformedResult = await response.Content.ReadAsStringAsync();
            
            // The transformer API returns the collection in a specific format
            // Extract the collection object from the response
            using var doc = JsonDocument.Parse(transformedResult);
            var collectionElement = doc.RootElement;
            
            // If the response has an "output" property, use that
            if (collectionElement.TryGetProperty("output", out var outputElement))
            {
                return outputElement.GetRawText();
            }
            
            return transformedResult;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Transformation failed: {ex.Message}");
            throw new InvalidOperationException("Failed to transform Swagger to Postman Collection format", ex);
        }
    }

    private static async Task<string?> GetCollectionIdByNameAsync(string collectionName)
    {
        try
        {
            var response = await HttpClient.GetAsync($"{PostmanApiBaseUrl}/collections");
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Failed to retrieve collections: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseContent);
            
            if (doc.RootElement.TryGetProperty("collections", out var collections))
            {
                foreach (var collection in collections.EnumerateArray())
                {
                    if (collection.TryGetProperty("name", out var nameProperty) &&
                        collection.TryGetProperty("uid", out var idProperty))
                    {
                        if (nameProperty.GetString() == collectionName)
                        {
                            return idProperty.GetString();
                        }
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error checking for existing collection: {ex.Message}");
            throw;
        }
    }

    private static async Task UpdateCollectionAsync(string collectionId, string postmanCollection)
    {
        try
        {
            // Parse the collection to ensure it's valid JSON
            using var collectionDoc = JsonDocument.Parse(postmanCollection);

            var updatePayload = new
            {
                collection = collectionDoc.RootElement
            };

            var content = new StringContent(
                JsonSerializer.Serialize(updatePayload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await HttpClient.PutAsync($"{PostmanApiBaseUrl}/collections/{collectionId}", content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Failed to update collection: {response.StatusCode} - {errorContent}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating collection: {ex.Message}");
            throw;
        }
    }

    private static async Task CreateCollectionAsync(string collectionName, string postmanCollection)
    {
        try
        {
            // Parse the collection and ensure it has a name
            using var collectionDoc = JsonDocument.Parse(postmanCollection);

            // Create a new JSON object with the name property set
            var collectionWithName = new Dictionary<string, object>();

            foreach (var property in collectionDoc.RootElement.EnumerateObject())
            {
                collectionWithName[property.Name] = JsonSerializer.Deserialize<object>(property.Value.GetRawText())!;
            }

            // Override the name with the provided collectionName
            collectionWithName["name"] = collectionName;

            var createPayload = new
            {
                collection = collectionWithName
            };

            var content = new StringContent(
                JsonSerializer.Serialize(createPayload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await HttpClient.PostAsync($"{PostmanApiBaseUrl}/collections", content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Failed to create collection: {response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            using var responseDoc = JsonDocument.Parse(responseContent);
            
            if (responseDoc.RootElement.TryGetProperty("collection", out var createdCollection) &&
                createdCollection.TryGetProperty("uid", out var uid))
            {
                Console.WriteLine($"New collection created with ID: {uid.GetString()}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating collection: {ex.Message}");
            throw;
        }
    }

    private static async Task<string?> LoadCachedSwaggerAsync()
    {
        try
        {
            if (!File.Exists(CacheFileName))
            {
                Console.WriteLine("No cache file found");
                return null;
            }

            var cachedContent = await File.ReadAllTextAsync(CacheFileName);
            Console.WriteLine("Cache loaded successfully");
            return cachedContent;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to load cache: {ex.Message}");
            return null;
        }
    }

    private static async Task SaveCachedSwaggerAsync(string swaggerJson)
    {
        try
        {
            await File.WriteAllTextAsync(CacheFileName, swaggerJson);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to save cache: {ex.Message}");
        }
    }
}
