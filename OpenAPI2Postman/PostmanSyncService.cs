using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OpenAPI2Postman.Postman;
using Swashbuckle.AspNetCore.Swagger;

namespace OpenAPI2Postman;

public static class PostmanSyncService
{
    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection in the default workspace
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="services">Service provider</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    public static async Task SyncSwaggerToPostmanAsync(
        this IServiceProvider services,
        string postmanApiKey,
        string version = "v1")
    {
        // Use default workspace (null = user's default workspace)
        await SyncSwaggerToPostmanCoreAsync(services, workspaceId: null, postmanApiKey, version);
    }

    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection by workspace name
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="services">Service provider</param>
    /// <param name="workspaceName">Workspace name (must be unique)</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    /// <exception cref="InvalidOperationException">Thrown when multiple workspaces with the same name exist</exception>
    public static async Task SyncSwaggerToPostmanByWorkspaceNameAsync(
        this IServiceProvider services,
        string workspaceName,
        string postmanApiKey,
        string version = "v1")
    {
        Console.WriteLine($"Looking up workspace by name: '{workspaceName}'...");

        var workspace = await WorkspaceService.GetWorkspaceByNameWithValidation(workspaceName, postmanApiKey);

        Console.WriteLine($"Found unique workspace: '{workspace.Name}' (ID: {workspace.Id})");

        await SyncSwaggerToPostmanCoreAsync(services, workspace.Id, postmanApiKey, version);
    }

    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection by workspace ID
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="services">Service provider</param>
    /// <param name="workspaceId">Workspace ID</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    /// <exception cref="InvalidOperationException">Thrown when the workspace ID is not valid</exception>
    public static async Task SyncSwaggerToPostmanByWorkspaceIdAsync(
        this IServiceProvider services,
        string workspaceId,
        string postmanApiKey,
        string version = "v1")
    {
        Console.WriteLine($"Validating workspace ID: '{workspaceId}'...");

        await WorkspaceService.ValidateWorkspaceId(workspaceId, postmanApiKey);

        Console.WriteLine("Workspace ID validated successfully");

        await SyncSwaggerToPostmanCoreAsync(services, workspaceId, postmanApiKey, version);
    }

    /// <summary>
    /// Core synchronization logic
    /// </summary>
    private static async Task SyncSwaggerToPostmanCoreAsync(
        IServiceProvider services,
        string? workspaceId,
        string postmanApiKey,
        string version)
    {
        if (string.IsNullOrWhiteSpace(postmanApiKey))
            throw new ArgumentException("Postman API key cannot be null or empty", nameof(postmanApiKey));
        if (services == null)
            throw new ArgumentNullException(nameof(services));

        try
        {
            Console.WriteLine("Starting Swagger to Postman synchronization...");

            // Step 1: Retrieve Swagger JSON
            Console.WriteLine($"Retrieving Swagger/OpenAPI specification (version: {version})...");
            var swaggerJson = await RetrieveSwaggerJsonAsync(services, version);
            Console.WriteLine($"Successfully retrieved Swagger specification ({swaggerJson.Length} characters)");

            // Compute hash for comparison
            var currentHash = SwaggerCache.ComputeHash(swaggerJson);

            // Step 2: Load cached swagger
            Console.WriteLine("Checking local cache...");
            var cache = SwaggerCache.Load(PostmanConstants.CacheFileName);

            // Step 3: Compare hash
            if (cache != null && cache.SwaggerHash == currentHash)
            {
                Console.WriteLine("Swagger specification unchanged. Skipping Postman sync.");
                return;
            }

            Console.WriteLine("Swagger specification has changed or no cache found. Proceeding with sync...");

            // Step 4: Import new collection using Import API
            // On first run, collection name comes from OpenAPI spec's info.title
            // On subsequent runs, we'll rename to cached name after import
            Console.WriteLine("Importing OpenAPI to Postman...");
            var importResult = await CollectionService.ImportFromOpenApi(
                openApiJson: swaggerJson,
                apiKey: postmanApiKey,
                workspaceId: workspaceId
            );

            var newCollection = importResult.Collections?.FirstOrDefault();
            if (newCollection == null)
            {
                throw new InvalidOperationException("Import succeeded but no collection was returned");
            }

            Console.WriteLine($"Collection imported successfully: '{newCollection.Name}' (ID: {newCollection.Id})");

            // Step 5: Rename collection to cached name if cache exists
            // This ensures collection name remains consistent across updates
            if (cache != null && !string.IsNullOrEmpty(cache.CollectionName))
            {
                Console.WriteLine($"Renaming collection to cached name: '{cache.CollectionName}'...");
                await CollectionService.RenameCollection(
                    collectionId: newCollection.Uid!,
                    newName: cache.CollectionName,
                    apiKey: postmanApiKey
                );
            }
            else
            {
                Console.WriteLine($"First run - using collection name from OpenAPI spec: '{newCollection.Name}'");
            }

            // Step 6: Delete old collection if cache exists
            if (cache != null && !string.IsNullOrEmpty(cache.CollectionId))
            {
                try
                {
                    Console.WriteLine($"Deleting old collection (ID: {cache.CollectionId})...");
                    await CollectionService.DeleteCollection(
                        collectionId: cache.CollectionId,
                        apiKey: postmanApiKey
                    );
                    Console.WriteLine("Old collection deleted successfully");
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Warning: Failed to delete old collection: {ex.Message}");
                }
            }

            // Step 7: Update or create cache
            // Collection name is persisted from either cache or newly imported collection
            Console.WriteLine("Updating cache...");
            var collectionName = cache?.CollectionName ?? newCollection.Name;

            var newCache = new SwaggerCache
            {
                SwaggerJson = swaggerJson,
                SwaggerHash = currentHash,
                WorkspaceId = workspaceId,
                CollectionId = newCollection.Uid,
                CollectionName = collectionName
            };

            newCache.Save(PostmanConstants.CacheFileName);
            Console.WriteLine($"Cache updated successfully - Collection: '{collectionName}'");

            Console.WriteLine("Synchronization completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during synchronization: {ex.Message}");
            throw;
        }
    }

    private static async Task<string> RetrieveSwaggerJsonAsync(IServiceProvider services, string version = "v1")
    {
        try
        {
            var swaggerProvider = services.GetRequiredService<ISwaggerProvider>();
            var swaggerDoc = swaggerProvider.GetSwagger(version);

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
}
