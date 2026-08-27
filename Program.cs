using System.Threading.RateLimiting;
using InventoryHub.Data;
using InventoryHub.Middleware;
using InventoryHub.Services;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ----------------------------------------------------------

builder.Services.AddControllers();
builder.Services.AddMemoryCache();

// Data layer: one shared in-memory store for the whole app's lifetime.
builder.Services.AddSingleton<InventoryStore>();
builder.Services.AddScoped<IInventoryService, InventoryService>();

// Gzip/Brotli compression for JSON API responses and static assets —
// meaningfully shrinks payloads for larger inventory pages with near-zero cost.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "application/json" });
});

// Basic fixed-window rate limiting so a runaway client (or accidental
// front-end retry loop) can't hammer the API.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("api", limiterOptions =>
    {
        limiterOptions.PermitLimit = builder.Configuration.GetValue<int?>("RateLimit:PermitLimit") ?? 120;
        limiterOptions.Window = TimeSpan.FromSeconds(
            builder.Configuration.GetValue<int?>("RateLimit:WindowSeconds") ?? 60);
        limiterOptions.QueueLimit = 0;
    });
});

// Permissive CORS kept for local API testing (Postman, a separately-hosted
// front end, etc). The bundled front end is served from the same origin so
// it does not rely on this in normal use.
builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

var app = builder.Build();

// ---- Middleware pipeline ------------------------------------------------

app.UseResponseCompression();
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("Default");
app.UseRateLimiter();

app.UseDefaultFiles();   // serves wwwroot/index.html at "/"
app.UseStaticFiles();    // serves wwwroot/styles.css, app.js, api.js, etc.

app.MapControllers().RequireRateLimiting("api");

app.Run();
