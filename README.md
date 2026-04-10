# OpenAPI2Postman

A .NET library to synchronize Swagger/OpenAPI specifications to Postman collections with intelligent caching.

## Quick Start

```csharp
// In your ASP.NET Core Program.cs
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Sync your API to Postman with one line!
await app.Services.SyncSwaggerToPostmanAsync(
    collectionName: "My API Collection",
    postmanApiKey: "PMAK-your-api-key"
);

app.Run();
```

## Features

- ✅ Programmatically retrieves Swagger/OpenAPI JSON using ASP.NET Core's `ISwaggerProvider`
- ✅ Transforms OpenAPI to Postman Collection using Postman's official Transformer API
- ✅ Automatically creates or updates Postman collections
- ✅ Intelligent caching - only syncs when the specification changes
- ✅ Comprehensive logging for troubleshooting
- ✅ Proper error handling

## Installation

```bash
dotnet add package OpenAPI2Postman
```

## Usage

### Basic Setup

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

// Sync to Postman using the extension method
await app.Services.SyncSwaggerToPostmanAsync(
    collectionName: "My API Collection",
    postmanApiKey: "PMAK-your-postman-api-key"
);

app.Run();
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
    collectionName: "My API Collection",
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
        collectionName: "Production API",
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
            collectionName: "My API",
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
3. **Transform**: If changed, converts OpenAPI to Postman Collection format using Postman's Transformer API
4. **Sync**: Creates a new collection or updates existing one in Postman
5. **Cache**: Saves the current specification to avoid unnecessary syncs

## Caching

The library maintains a local cache file (`swagger-cache.json`) to track changes. The sync only occurs when:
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
    collectionName: "My API",
    postmanApiKey: Environment.GetEnvironmentVariable("POSTMAN_API_KEY")!
);
```

#### Option 2: Configuration File (appsettings.json)

```json
{
  "Postman": {
    "ApiKey": "PMAK-your-api-key-here",
    "CollectionName": "My API Collection"
  }
}
```

Then in your code:
```csharp
await app.Services.SyncSwaggerToPostmanAsync(
    collectionName: builder.Configuration["Postman:CollectionName"]!,
    postmanApiKey: builder.Configuration["Postman:ApiKey"]!
);
```

#### Option 3: User Secrets (Development)

```bash
dotnet user-secrets init
dotnet user-secrets set "Postman:ApiKey" "PMAK-your-api-key-here"
```

### Swagger Version

By default, the library retrieves the "v1" Swagger document. If you need a different version, you can fork and modify the source code in the `RetrieveSwaggerJsonAsync` method.

## License

MIT

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

## Support

For issues and feature requests, please use the [GitHub issue tracker](https://github.com/bugzyGeek/OpenAPI2Postman/issues).