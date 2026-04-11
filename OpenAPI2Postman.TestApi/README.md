# OpenAPI2Postman Test API

A comprehensive test API for demonstrating and testing the **OpenAPI2Postman** library functionality.

## Features

This test API includes:
- ✅ **Multiple HTTP Methods**: GET, POST, PUT, DELETE
- ✅ **RESTful Endpoints**: Products, Weather, Health Check
- ✅ **Swagger/OpenAPI Integration**: Full documentation
- ✅ **OpenAPI2Postman Integration**: Manual and automatic sync
- ✅ **Tags and Descriptions**: Well-documented API

## Available Endpoints

### Weather
- `GET /weatherforecast` - Get 5-day weather forecast

### Products
- `GET /products` - Get all products
- `GET /products/{id}` - Get product by ID
- `GET /products/category/{category}` - Get products by category
- `POST /products` - Create a new product
- `PUT /products/{id}` - Update a product
- `DELETE /products/{id}` - Delete a product

### Admin
- `POST /sync-postman` - Manually trigger Postman synchronization

### System
- `GET /health` - API health check

## Running the Test API

### 1. Run the API

```bash
cd OpenAPI2Postman.TestApi
dotnet run
```

The API will start at `https://localhost:5001` (or similar).

### 2. Access Swagger UI

Open your browser and navigate to:
```
https://localhost:5001
```

You'll see the Swagger UI with all available endpoints.

## Testing OpenAPI2Postman Integration

### Option 1: Automatic Sync on Startup

1. Set your Postman API key as an environment variable:

```powershell
# PowerShell
$env:POSTMAN_API_KEY="PMAK-your-api-key-here"

# Or in appsettings.json
{
  "Postman": {
    "ApiKey": "PMAK-your-api-key-here",
    "CollectionName": "OpenAPI2Postman Test API"
  }
}
```

2. Uncomment the sync code in `Program.cs`:

```csharp
var postmanApiKey = builder.Configuration["Postman:ApiKey"] 
    ?? Environment.GetEnvironmentVariable("POSTMAN_API_KEY");

if (!string.IsNullOrEmpty(postmanApiKey))
{
    await app.Services.SyncSwaggerToPostmanAsync(
        collectionName: "OpenAPI2Postman Test API",
        postmanApiKey: postmanApiKey
    );
}
```

3. Run the API - it will automatically sync to Postman on startup!

### Option 2: Manual Sync via API Endpoint

Use the `/sync-postman` endpoint to manually trigger synchronization:

**Using PowerShell:**
```powershell
$body = @{
    collectionName = "My Test Collection"
    apiKey = "PMAK-your-api-key-here"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/sync-postman" `
    -Method POST `
    -Body $body `
    -ContentType "application/json"
```

**Using cURL:**
```bash
curl -X POST https://localhost:5001/sync-postman \
  -H "Content-Type: application/json" \
  -d '{
    "collectionName": "My Test Collection",
    "apiKey": "PMAK-your-api-key-here"
  }'
```

**Using Swagger UI:**
1. Navigate to `https://localhost:5001`
2. Find the `/sync-postman` endpoint under "Admin"
3. Click "Try it out"
4. Fill in the request body:
   ```json
   {
     "collectionName": "My Test Collection",
     "apiKey": "PMAK-your-api-key-here"
   }
   ```
5. Click "Execute"

## Testing Endpoints

### Example: Get All Products

```powershell
Invoke-RestMethod -Uri "https://localhost:5001/products"
```

### Example: Create a Product

```powershell
$newProduct = @{
    name = "Headphones"
    price = 149.99
    category = "Electronics"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/products" `
    -Method POST `
    -Body $newProduct `
    -ContentType "application/json"
```

### Example: Update a Product

```powershell
$updatedProduct = @{
    name = "Wireless Headphones"
    price = 179.99
    category = "Electronics"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:5001/products/1" `
    -Method PUT `
    -Body $updatedProduct `
    -ContentType "application/json"
```

### Example: Delete a Product

```powershell
Invoke-RestMethod -Uri "https://localhost:5001/products/1" -Method DELETE
```

## Verify in Postman

After syncing, you can verify the collection in Postman:

1. Open Postman
2. Go to "Collections" in the sidebar
3. Find "OpenAPI2Postman Test API" (or your custom collection name)
4. All endpoints should be organized by tags:
   - Weather
   - Products
   - Admin
   - System
5. Click on any request to see:
   - Pre-filled URLs
   - HTTP methods
   - Request/response examples
   - Parameter descriptions

## Cache Behavior

The OpenAPI2Postman library caches the Swagger spec in `swagger-cache.json`:

- First run: Creates the collection in Postman
- Subsequent runs: Only syncs if the API has changed
- To force a sync: Delete `swagger-cache.json`

## Configuration

### appsettings.json

```json
{
  "Postman": {
    "ApiKey": "PMAK-your-key-here",
    "CollectionName": "OpenAPI2Postman Test API"
  }
}
```

### appsettings.Development.json (for local testing)

Create this file to keep your API key separate:

```json
{
  "Postman": {
    "ApiKey": "PMAK-your-development-key"
  }
}
```

**Important**: Add `appsettings.Development.json` to `.gitignore` to avoid committing your API key!

## Development Tips

1. **Hot Reload**: The API supports hot reload - changes to code will reflect without restart
2. **Swagger Updates**: Changes to endpoints automatically update in Swagger UI
3. **Test Cycle**: 
   - Make API changes
   - Check Swagger UI
   - Sync to Postman
   - Verify in Postman
   - Test endpoints

## Troubleshooting

### Swagger UI not showing

- Ensure you're navigating to the root URL (not /swagger)
- Check that `UseSwaggerUI` has `RoutePrefix = string.Empty`

### Sync failing

- Verify your Postman API key is valid
- Check the console output for detailed error messages
- Ensure you have internet connectivity
- Check that ISwaggerProvider is registered (should be automatic with AddSwaggerGen)

### Cache not updating

- Delete `swagger-cache.json` manually
- Restart the application
- Check file permissions

## Project Structure

```
OpenAPI2Postman.TestApi/
├── Program.cs              # Main API configuration and endpoints
├── appsettings.json        # Configuration
├── OpenAPI2Postman.TestApi.csproj
└── README.md              # This file
```

## Next Steps

1. ✅ Run the API
2. ✅ Explore Swagger UI
3. ✅ Set up your Postman API key
4. ✅ Test the sync functionality
5. ✅ Verify the collection in Postman
6. ✅ Make API changes and see them sync automatically

## Support

For issues or questions:
- Main Library: [OpenAPI2Postman GitHub](https://github.com/bugzyGeek/OpenAPI2Postman)
- API Issues: Check the console output for detailed logs
