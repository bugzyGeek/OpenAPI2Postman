# OpenAPI2Postman

A .NET library to synchronize Swagger/OpenAPI specifications to Postman collections with intelligent caching.

## Quick Start

```csharp
// In your ASP.NET Core Program.cs
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Sync your API to Postman with one line!
// Collection name is automatically taken from your OpenAPI spec's info.title
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: "PMAK-your-api-key"
    // version: "v1" (optional, defaults to "v1")
);

app.Run();
```

## Features

- ✅ Programmatically retrieves Swagger/OpenAPI JSON using ASP.NET Core's `ISwaggerProvider`
- ✅ Uses Postman's official Import API to convert OpenAPI to Postman Collection
- ✅ Automatically creates or updates Postman collections
- ✅ Collection naming from OpenAPI spec (info.title) with persistent caching
- ✅ Support for default workspace, workspace by name, or workspace by ID
- ✅ Intelligent caching - only syncs when the specification changes
- ✅ Comprehensive logging for troubleshooting
- ✅ Proper error handling

## Installation

```bash
dotnet add package OpenAPI2Postman
```

## Usage

### Basic Setup (Default Workspace)

```csharp
using OpenAPI2Postman;

// In your ASP.NET Core application (e.g., Program.cs)
var builder = WebApplication.CreateBuilder(args);

// Add Swagger services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure Swagger
app.UseSwagger();
app.UseSwaggerUI();

// Sync to Postman - collection name comes from OpenAPI spec's info.title
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: "PMAK-your-postman-api-key"
    // version: "v1" (optional, defaults to "v1")
);

app.Run();
```

### Sync to Specific Workspace by Name

```csharp
await app.Services.SyncSwaggerToPostmanByWorkspaceNameAsync(
    workspaceName: "My Team Workspace",
    postmanApiKey: "PMAK-your-postman-api-key"
    // version: "v1" (optional, defaults to "v1")
);
```

### Sync to Specific Workspace by ID

```csharp
await app.Services.SyncSwaggerToPostmanByWorkspaceIdAsync(
    workspaceId: "12345678-1234-1234-1234-123456789abc",
    postmanApiKey: "PMAK-your-postman-api-key"
    // version: "v1" (optional, defaults to "v1")
);
```

### Using Environment Variables

Store your API key securely using environment variables or configuration:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Sync using environment variable or configuration
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: Environment.GetEnvironmentVariable("POSTMAN_API_KEY") 
        ?? builder.Configuration["Postman:ApiKey"]!
);

app.Run();
```

### Conditional Sync Based on Environment

Only sync in specific environments (e.g., production):

```csharp
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Only sync in production environment
if (app.Environment.IsProduction())
{
    await app.Services.SyncSwaggerToPostmanAsync(
        postmanApiKey: builder.Configuration["Postman:ApiKey"]!
    );
}

app.Run();
```

### Manual Trigger via API Endpoint

Create an endpoint to manually trigger synchronization:

```csharp
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Endpoint to manually trigger sync
app.MapPost("/admin/sync-postman", async (IServiceProvider services, IConfiguration config) =>
{
    try
    {
        await services.SyncSwaggerToPostmanAsync(
            postmanApiKey: config["Postman:ApiKey"]!
        );
        return Results.Ok(new { message = "Sync completed successfully" });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.RequireAuthorization(); // Protect this endpoint

app.Run();
```

## Requirements

- .NET 10.0 or higher
- Swashbuckle.AspNetCore.Swagger configured in your ASP.NET Core application
- Valid Postman API key ([Get one here](https://www.postman.com/settings/me/api-keys))

## How It Works

1. **Retrieve**: Gets the OpenAPI specification from your application using `ISwaggerProvider`
2. **Check Cache**: Compares with locally cached specification (`swagger-cache.json`)
3. **Import**: If changed, imports OpenAPI to Postman using Postman's Import API
4. **Naming**: On first run, collection name comes from OpenAPI spec's `info.title`; on subsequent runs, the cached name is preserved
5. **Update**: Replaces old collection with new one (delete old, keep new)
6. **Cache**: Saves the current specification, collection ID, and collection name to avoid unnecessary syncs

## Caching

The library maintains a local cache file (`swagger-cache.json`) to track changes. The cache stores:
- OpenAPI specification hash
- Collection ID and name
- Workspace ID (if specified)

The sync only occurs when:
- No cache file exists (first run)
- The OpenAPI specification has changed

This prevents unnecessary API calls to Postman and improves performance.

## Error Handling

The library provides detailed error messages and throws exceptions for:
- Missing or invalid Postman API key
- ISwaggerProvider not registered
- Failed HTTP requests to Postman API
- Transformation failures

All operations are logged to the console for easy troubleshooting.

## Configuration

### Postman API Key

Get your Postman API key from: https://www.postman.com/settings/me/api-keys

**Best Practice**: Never hardcode your API key. Use one of these approaches:

#### Option 1: Environment Variables

```bash
# Windows PowerShell
$env:POSTMAN_API_KEY="PMAK-your-api-key-here"

# Windows CMD
set POSTMAN_API_KEY=PMAK-your-api-key-here

# Linux/Mac
export POSTMAN_API_KEY=PMAK-your-api-key-here
```

Then in your code:
```csharp
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: Environment.GetEnvironmentVariable("POSTMAN_API_KEY")!
);
```

#### Option 2: Configuration File (appsettings.json)

```json
{
  "Postman": {
    "ApiKey": "PMAK-your-api-key-here",
    "WorkspaceName": "My Team Workspace"
  }
}
```

Then in your code:
```csharp
// Option A: Default workspace
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: builder.Configuration["Postman:ApiKey"]!
);

// Option B: Specific workspace
await app.Services.SyncSwaggerToPostmanByWorkspaceNameAsync(
    workspaceName: builder.Configuration["Postman:WorkspaceName"]!,
    postmanApiKey: builder.Configuration["Postman:ApiKey"]!
);
```

#### Option 3: User Secrets (Development)

```bash
dotnet user-secrets init
dotnet user-secrets set "Postman:ApiKey" "PMAK-your-api-key-here"
```

### Swagger Version

By default, the library retrieves the "v1" Swagger document. You can specify a different version:

```csharp
await app.Services.SyncSwaggerToPostmanAsync(
    postmanApiKey: "PMAK-your-api-key",
    version: "v2"  // or "v3", etc.
);
```

### Collection Naming

The collection name is automatically taken from your OpenAPI specification's `info.title` field on first run. To change the collection name:

1. Update the `title` in your Swagger configuration:
```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "My Custom API Name",
        Version = "v1" 
    });
});
```

2. Delete the `swagger-cache.json` file
3. Run the sync again

The new name will be persisted in the cache for future syncs.

## License

MIT

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Support

For issues and feature requests, please use the [GitHub issue tracker](https://github.com/bugzyGeek/OpenAPI2Postman/issues).