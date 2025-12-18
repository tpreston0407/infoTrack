using System.Text.Json;
using System.Text.Json.Serialization;
using BookSearch.Services;
using BookSearch.Services.Interfaces;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure global JSON serialization options
builder.Services.AddSingleton<JsonSerializerOptions>(sp =>
{
    return new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };
});

// Also configure for HTTP endpoints
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.WriteIndented = true;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

// Add services to the container
builder.Services.AddControllers();

// Todo: configure CORS
// builder.Services.AddCors(options =>
// {
//     options.AddPolicy("AllowReactApp", policy =>
//     {
//         policy.WithOrigins(
//                 builder.Configuration["CorsOrigins"] ?? "http://localhost:3000")
//               .AllowAnyHeader()
//               .AllowAnyMethod()
//               .AllowCredentials();
//     });
// });

// Get config keys for services
var geminiApiKey = builder.Configuration["Gemini:ApiKey"]
    ?? throw new InvalidOperationException("Gemini API key is not configured");

var openlibraryBaseUrl = builder.Configuration["OpenLibrary:BaseUrl"]
    ?? throw new InvalidOperationException("OpenLibrary base URL is not configured");


// Configure HttpClient for external services
builder.Services.AddHttpClient("OpenLibrary", client =>
{
    client.BaseAddress = new Uri($"{openlibraryBaseUrl}/");
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.Add("User-Agent", "BookSearchAPI/1.0");
});

// Register as singleton (prompts are cached)
builder.Services.AddSingleton<PromptLoader>();

builder.Services.AddScoped<IAiService, GeminiAiService>();
builder.Services.AddScoped<IOpenLibraryService, OpenLibraryService>();
builder.Services.AddScoped<IBookMatchingService, BookMatchingService>();
builder.Services.AddScoped<IBookSearchService, BookSearchService>();

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Book Search API",
        Version = "v1",
        Description = "API for searching books using AI-powered query extraction and Open Library data",
        Contact = new OpenApiContact
        {
            Name = "Book Search Team"
        }
    });
});

// Add logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Book Search API v1");
        options.RoutePrefix = string.Empty; // Serve Swagger UI at the app's root
    });
}

app.UseHttpsRedirection();

// app.UseCors("AllowReactApp");

app.MapControllers();

// Global exception handler
app.UseExceptionHandler("/error");
app.Map("/error", (HttpContext context) =>
{
    return Results.Problem(
        title: "An error occurred",
        statusCode: StatusCodes.Status500InternalServerError);
});

app.Run();
