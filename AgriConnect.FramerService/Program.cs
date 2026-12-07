
using AgriConnect.FramerService.Data;
using AgriConnect.FramerService.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// =====================================
// CONTROLLERS AND SERVICES
// =====================================

builder.Services.AddControllers();

builder.Services.AddScoped<ActivityLogger>();
builder.Services.AddScoped<JwtTokenService>();

builder.Services.AddHttpClient();

// =====================================
// DATABASE CONNECTION
// =====================================

var connectionString =
    builder.Configuration.GetConnectionString("FarmerConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Farmer database connection string is missing.");
}

builder.Services.AddDbContext<FarmerDbContext>(options =>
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

// =====================================
// OPENAPI
// =====================================

builder.Services.AddOpenApi();

var app = builder.Build();

// =====================================
// DATABASE CONNECTION CHECK
// =====================================

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<FarmerDbContext>();

    try
    {
        Console.WriteLine("Checking Farmer Database...");

        bool connected = db.Database.CanConnect();

        Console.WriteLine(
            "Farmer Database Connected: " + connected);
    }
    catch (Exception ex)
    {
        Console.WriteLine("Database Connection Error:");
        Console.WriteLine(ex.Message);
    }
}

// =====================================
// REQUEST PIPELINE
// =====================================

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
