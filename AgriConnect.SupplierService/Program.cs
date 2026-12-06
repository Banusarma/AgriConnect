
using AgriConnect.SupplierService.Data;
using AgriConnect.SupplierService.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Register controllers.
builder.Services.AddControllers();

// Register services.
builder.Services.AddScoped<ActivityLogger>();
builder.Services.AddScoped<JwtTokenService>();

// Configure Supplier database.
var connectionString =
    builder.Configuration.GetConnectionString("SupplierConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Supplier database connection string is missing.");
}

builder.Services.AddDbContext<SupplierDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure Farmer API HTTP client.
var farmerApiUrl = builder.Configuration["FarmerApi"];

if (!Uri.TryCreate(
        farmerApiUrl,
        UriKind.Absolute,
        out var farmerApiUri)
    || (farmerApiUri.Scheme != Uri.UriSchemeHttp &&
        farmerApiUri.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException(
        "Farmer API URL is missing or invalid.");
}

builder.Services.AddHttpClient("FarmerApi", client =>
{
    client.BaseAddress = farmerApiUri;
});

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

// Configure OpenAPI.
builder.Services.AddOpenApi();

var app = builder.Build();

// Check database connection.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<SupplierDbContext>();

    try
    {
        Console.WriteLine("Checking Supplier Database...");

        bool connected = db.Database.CanConnect();

        Console.WriteLine(
            "Supplier Database Connected: " + connected);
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
