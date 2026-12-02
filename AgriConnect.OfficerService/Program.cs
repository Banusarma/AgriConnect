
using AgriConnect.OfficerService.Data;
using AgriConnect.OfficerService.Models;
using AgriConnect.OfficerService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Register services.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<ActivityLogger>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<PasswordHasher<AgricultureOfficer>>();

// Configure HTTP clients.
string? farmerApiUrl =
    builder.Configuration["ApiSettings:FarmerApi"];

string? supplierApiUrl =
    builder.Configuration["ApiSettings:SupplierApi"];

if (!Uri.TryCreate(
        farmerApiUrl,
        UriKind.Absolute,
        out var farmerUri)
    || (farmerUri.Scheme != Uri.UriSchemeHttp &&
        farmerUri.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException(
        "Farmer API URL is missing or invalid.");
}

if (!Uri.TryCreate(
        supplierApiUrl,
        UriKind.Absolute,
        out var supplierUri)
    || (supplierUri.Scheme != Uri.UriSchemeHttp &&
        supplierUri.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException(
        "Supplier API URL is missing or invalid.");
}

builder.Services.AddHttpClient("FarmerApi", client =>
{
    client.BaseAddress = farmerUri;
});

builder.Services.AddHttpClient("SupplierApi", client =>
{
    client.BaseAddress = supplierUri;
});

// Configure Officer database.
string? connectionString =
    builder.Configuration.GetConnectionString("OfficerConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Officer database connection string is missing.");
}

builder.Services.AddDbContext<OfficerDbContext>(options =>
    options.UseSqlServer(connectionString));

// =====================================
// JWT AUTHENTICATION
// =====================================

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience) ||
    string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "JWT configuration is incomplete.");
}

byte[] keyBytes;

try
{
    keyBytes = Convert.FromBase64String(jwtKey);
}
catch (FormatException)
{
    throw new InvalidOperationException(
        "JWT signing key must be a valid Base64 value.");
}

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 bytes.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey =
                    new SymmetricSecurityKey(keyBytes),

                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Check database connection.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<OfficerDbContext>();

    try
    {
        Console.WriteLine("Checking Officer Database...");

        bool connected = db.Database.CanConnect();

        Console.WriteLine(
            "Officer Database Connected: " + connected);
    }
    catch (Exception ex)
    {
        Console.WriteLine("Database Connection Error:");
        Console.WriteLine(ex.Message);
    }
}

// Configure HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
