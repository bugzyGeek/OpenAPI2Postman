using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using OpenAPI2Postman.Postman;
using Swashbuckle.AspNetCore.Swagger;

namespace OpenAPI2Postman;

/// <summary>
/// Provides extension methods for synchronizing OpenAPI/Swagger documentation to Postman collections
/// </summary>
public static class PostmanSyncService
{
    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection in the default workspace
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="app">Web application</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    public static async Task SyncSwaggerToPostmanAsync(
        this WebApplication app,
        string postmanApiKey,
        string version = "v1")
    {
        // Use default workspace (null = user's default workspace)
        await Register(app, workspaceId: null, postmanApiKey, version);
    }

    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection by workspace name
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="app">Web application</param>
    /// <param name="workspaceName">Workspace name (must be unique)</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    /// <exception cref="InvalidOperationException">Thrown when multiple workspaces with the same name exist</exception>
    public static async Task SyncSwaggerToPostmanByWorkspaceNameAsync(
        this WebApplication app,
        string workspaceName,
        string postmanApiKey,
        string version = "v1")
    {
        Console.WriteLine($"Looking up workspace by name: '{workspaceName}'...");

        var workspace = await WorkspaceService.GetWorkspaceByNameWithValidation(workspaceName, postmanApiKey);

        Console.WriteLine($"Found unique workspace: '{workspace.Name}' (ID: {workspace.Id})");

        await Register(app, workspace.Id, postmanApiKey, version);
    }

    /// <summary>
    /// Synchronizes Swagger/OpenAPI documentation to Postman collection by workspace ID
    /// Collection name is taken from OpenAPI spec on first run, then persisted in cache
    /// </summary>
    /// <param name="app">Web application</param>
    /// <param name="workspaceId">Workspace ID</param>
    /// <param name="postmanApiKey">Postman API key</param>
    /// <param name="version">Swagger version (default: "v1")</param>
    /// <exception cref="InvalidOperationException">Thrown when the workspace ID is not valid</exception>
    public static async Task SyncSwaggerToPostmanByWorkspaceIdAsync(
        this WebApplication app,
        string workspaceId,
        string postmanApiKey,
        string version = "v1")
    {
        Console.WriteLine($"Validating workspace ID: '{workspaceId}'...");

        await WorkspaceService.ValidateWorkspaceId(workspaceId, postmanApiKey);

        Console.WriteLine("Workspace ID validated successfully");

        await Register(app, workspaceId, postmanApiKey, version);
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
        ArgumentNullException.ThrowIfNull(services);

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
            var cache = SwaggerCache.Load(PostmanConstants.CacheFileNameById(workspaceId));

            // Step 3: Compare hash and workspace
            // Skip sync only if both hash AND workspace are unchanged
            if (cache != null && cache.SwaggerHash == currentHash && cache.WorkspaceId == workspaceId)
            {
                Console.WriteLine("Swagger specification and workspace unchanged. Skipping Postman sync.");
                return;
            }

           if (cache != null && cache.SwaggerHash != currentHash)
            {
                Console.WriteLine("Swagger specification has changed. Proceeding with sync...");
            }
            else
            {
                Console.WriteLine("No cache found. Proceeding with sync...");
            }

            // Step 4: Import new collection using Import API
            // On first run, collection name comes from OpenAPI spec's info.title
            // On subsequent runs, we'll rename to cached name after import
            Console.WriteLine("Importing OpenAPI to Postman...");
            var importResult = await CollectionService.ImportFromOpenApi(
                openApiJson: swaggerJson,
                apiKey: postmanApiKey,
                workspaceId: workspaceId
            );

            var newCollection = importResult.Collections?.FirstOrDefault() ?? throw new InvalidOperationException("Import succeeded but no collection was returned");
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

            newCache.Save(PostmanConstants.CacheFileNameById(workspaceId));
            Console.WriteLine($"Cache updated successfully - Collection: '{collectionName}'");

            Console.WriteLine("Synchronization completed successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during synchronization: {ex.Message}");
            throw;
        }
    }

    private static Task Register(WebApplication app, string? workspaceId, string postmanApiKey, string version)
    {
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    // Small delay to ensure Swagger has fully initialized
                    await Task.Delay(1000);
                    await SyncSwaggerToPostmanCoreAsync(app.Services, workspaceId, postmanApiKey, version);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Auto-sync to Postman failed: {ex.Message}");
                }
            });
        });

        return Task.CompletedTask;
    }

    private static async Task<string> RetrieveSwaggerJsonAsync(IServiceProvider services, string version = "v1")
    {
        try
        {
            var swaggerProvider = services.GetRequiredService<ISwaggerProvider>();
            var swaggerDoc = swaggerProvider.GetSwagger(version);

            using var stream = new MemoryStream();
            var writer = new OpenApiJsonWriter(new StreamWriter(stream));

            swaggerDoc.SerializeAsV3(writer);
            await writer.FlushAsync();

            var swaggerJson = System.Text.Encoding.UTF8.GetString(stream.ToArray());
            return swaggerJson;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to retrieve Swagger specification: {ex.Message}");
            throw new InvalidOperationException("Unable to retrieve Swagger/OpenAPI specification. Ensure ISwaggerProvider is registered in services.", ex);
        }
    }
}
