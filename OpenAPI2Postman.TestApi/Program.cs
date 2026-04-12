using OpenAPI2Postman;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

// Add Swagger/OpenAPI services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "OpenAPI2Postman Test API",
        Version = "v1",
        Description = "A test API to demonstrate OpenAPI2Postman library functionality",
        Contact = new()
        {
            Name = "Conflux",
            Email = "support@example.com",
            Url = new Uri("https://github.com/bugzyGeek/OpenAPI2Postman")
        }
    });
});

var app = builder.Build();

// Configure Swagger middleware
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "OpenAPI2Postman Test API v1");
    options.RoutePrefix = string.Empty; // Serve Swagger UI at root
});

// Sync to Postman (optional - comment out if you don't want auto-sync)
// Uncomment and set your API key to test

var postmanApiKey = builder.Configuration["Postman:ApiKey"]
    ?? Environment.GetEnvironmentVariable("POSTMAN_API_KEY");

if (!string.IsNullOrEmpty(postmanApiKey))
{
    await app.SyncSwaggerToPostmanByWorkspaceIdAsync("a26146d8-6ac1-4c0a-aac7-dfdbe7c83f12",postmanApiKey);
}


app.UseHttpsRedirection();

// Sample data
var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

var products = new List<Product>
{
    new Product(1, "Laptop", 999.99m, "Electronics"),
    new Product(2, "Mouse", 29.99m, "Electronics"),
    new Product(3, "Keyboard", 79.99m, "Electronics"),
    new Product(4, "Monitor", 299.99m, "Electronics"),
    new Product(5, "Desk", 199.99m, "Furniture")
};

// GET Endpoints
app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast(
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return Results.Ok(forecast);
})
.WithName("GetWeatherForecast")
.WithTags("Weather")
.WithOpenApi(operation =>
{
    operation.Summary = "Get weather forecast";
    operation.Description = "Returns a 5-day weather forecast with random data";
    return operation;
});

app.MapGet("/products", () =>
{
    return Results.Ok(products);
})
.WithName("GetAllProducts")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Get all products";
    operation.Description = "Returns a list of all available products";
    return operation;
});

app.MapGet("/products/{id:int}", (int id) =>
{
    var product = products.FirstOrDefault(p => p.Id == id);
    return product is not null ? Results.Ok(product) : Results.NotFound(new { message = $"Product with ID {id} not found" });
})
.WithName("GetProductById")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Get product by ID";
    operation.Description = "Returns a single product by its unique identifier";
    return operation;
});

app.MapGet("/products/category/{category}", (string category) =>
{
    var categoryProducts = products.Where(p => 
        p.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();

    return categoryProducts.Any() 
        ? Results.Ok(categoryProducts) 
        : Results.NotFound(new { message = $"No products found in category '{category}'" });
})
.WithName("GetProductsByCategory")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Get products by category";
    operation.Description = "Returns all products in a specific category";
    return operation;
});
 
// POST Endpoints
app.MapPost("/products", (Product product) =>
{
    product = product with { Id = products.Max(p => p.Id) + 1 };
    products.Add(product);
    return Results.Created($"/products/{product.Id}", product);
})
.WithName("CreateProduct")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Create a new product";
    operation.Description = "Adds a new product to the catalog";
    return operation;
});

//app.MapPost("/sync-postman", async (PostmanSyncRequest request, IServiceProvider services) =>
//{
//    try
//    {
//        await services.SyncSwaggerToPostmanAsync(request.ApiKey);
//        return Results.Ok(new { message = "Successfully synced to Postman!" });
//    }
//    catch (Exception ex)
//    {
//        return Results.Problem(
//            detail: ex.Message,
//            statusCode: 500,
//            title: "Sync Failed"
//        );
//    }
//})
//.WithName("SyncToPostman")
//.WithTags("Admin")
//.WithOpenApi(operation =>
//{
//    operation.Summary = "Manually trigger Postman sync";
//    operation.Description = "Synchronizes the current API specification to a Postman collection";
//    return operation;
//});

// PUT Endpoint
app.MapPut("/products/{id:int}", (int id, Product updatedProduct) =>
{
    var index = products.FindIndex(p => p.Id == id);
    if (index == -1)
        return Results.NotFound(new { message = $"Product with ID {id} not found" });

    products[index] = updatedProduct with { Id = id };
    return Results.Ok(products[index]);
})
.WithName("UpdateProduct")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Update a product";
    operation.Description = "Updates an existing product by its ID";
    return operation;
});

// DELETE Endpoint
app.MapDelete("/products/{id:int}", (int id) =>
{
    var product = products.FirstOrDefault(p => p.Id == id);
    if (product is null)
        return Results.NotFound(new { message = $"Product with ID {id} not found" });

    products.Remove(product);
    return Results.Ok(new { message = $"Product with ID {id} deleted successfully" });
})
.WithName("DeleteProduct")
.WithTags("Products")
.WithOpenApi(operation =>
{
    operation.Summary = "Delete a product";
    operation.Description = "Removes a product from the catalog";
    return operation;
});

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new 
{ 
    status = "healthy", 
    timestamp = DateTime.UtcNow,
    version = "1.0.0"
}))
.WithName("HealthCheck")
.WithTags("System")
.WithOpenApi(operation =>
{
    operation.Summary = "Health check";
    operation.Description = "Returns the API health status";
    return operation;
});

Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine("OpenAPI2Postman Test API");
Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine($"Swagger UI: https://localhost:{app.Urls.FirstOrDefault()?.Split(':').LastOrDefault() ?? "5001"}");
Console.WriteLine("To sync to Postman:");
Console.WriteLine("  1. Set POSTMAN_API_KEY environment variable");
Console.WriteLine("  2. Uncomment the sync code in Program.cs");
Console.WriteLine("  OR");
Console.WriteLine("  POST to /sync-postman with { \"collectionName\": \"My API\", \"apiKey\": \"PMAK-xxx\" }");
Console.WriteLine("=".PadRight(80, '='));

app.Run();

// Models
record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

record Product(int Id, string Name, decimal Price, string Category);

record PostmanSyncRequest(string CollectionName, string ApiKey);

