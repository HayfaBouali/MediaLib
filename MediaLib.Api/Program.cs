using System.Threading.RateLimiting;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MediaLib")
    ?? throw new InvalidOperationException(
        "La chaîne de connexion 'MediaLib' est introuvable.");

builder.Services.AddDbContext<MediaLibDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentityCore<Utilisateur>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = true;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<MediaLibDbContext>()
    .AddSignInManager();

// Authentification JWT
var cleJwtBase64 = builder.Configuration["Jwt:SigningKey"];

if (string.IsNullOrWhiteSpace(cleJwtBase64))
{
    throw new InvalidOperationException(
        "Le secret 'Jwt:SigningKey' est manquant.");
}

var octetsCleJwt = Convert.FromBase64String(cleJwtBase64);

if (octetsCleJwt.Length < 32)
{
    throw new InvalidOperationException(
        "Le secret 'Jwt:SigningKey' doit contenir au moins 32 octets après décodage Base64.");
}

var cleJwt = new SymmetricSecurityKey(octetsCleJwt);

builder.Services.AddSingleton(cleJwt);
builder.Services.AddScoped<ValidationCompteJwt>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.EventsType = typeof(ValidationCompteJwt);

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "MediaLib.Api",

            ValidateAudience = true,
            ValidAudience = "MediaLib.Web",

            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = cleJwt,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },

            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PeutEmprunter", policy =>
        policy.RequireRole("Membre", "Bibliothecaire", "Admin"));

    options.AddPolicy("PeutGererCatalogue", policy =>
        policy.RequireRole("Bibliothecaire", "Admin"));

    options.AddPolicy("EstAdmin", policy =>
        policy.RequireRole("Admin"));
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

const string blazorCorsPolicy = "BlazorDev";

builder.Services.AddCors(options =>
{
    options.AddPolicy(blazorCorsPolicy, policy =>
    {
        policy.WithOrigins(
                "https://localhost:7176",
                "http://localhost:5001")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("AuthParIp", contexte =>
    {
        var adresseIp = contexte.Connection.RemoteIpAddress?.ToString()
            ?? "inconnue";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: adresseIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

builder.Services.AddScoped<ILivreService, LivreService>();
builder.Services.AddScoped<IEmpruntService, EmpruntService>();
builder.Services.AddScoped<SuiviEmpruntsService>();
builder.Services.AddHttpClient("Gemini", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    client.Timeout = TimeSpan.FromSeconds(60);
});
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<MediaLibDbContext>();

    await MediaLibSeeder.AjouterCategoriesAsync(db);
    await MediaLibSeeder.AjouterAuteursAsync(db);
    await MediaLibSeeder.AjouterLivresAsync(db);

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();
    await MediaLibSeeder.AjouterRolesAsync(roleManager);

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<Utilisateur>>();
    await MediaLibSeeder.AjouterComptesTestAsync(userManager, app.Configuration);

    var nombreCategories = await db.Categories.CountAsync();
    var nombreAuteurs = await db.Auteurs.CountAsync();
    var nombreLivres = await db.Livres.CountAsync();

    Console.WriteLine(
        $"Données SQL Server : {nombreCategories} catégories, " +
        $"{nombreAuteurs} auteurs, {nombreLivres} livres.");
}

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseCors(blazorCorsPolicy);
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();