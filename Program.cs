using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json;
using well_fresh_pharma.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy =>
    {
        policy
            .WithOrigins("http://127.0.0.1:5173", "http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Add DbContext with SQLite
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Data Source=well_fresh_pharma.db";
}
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString)
);

// Add Session services
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add Authentication
builder.Services.AddAuthentication("PharmacyCookie")
    .AddCookie("PharmacyCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "WellFreshPharmacyAuth";
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});

// Automatic image enrichment (Development only): downloads open-license images and stores them under wwwroot.
builder.Services.AddHttpClient<OpenLicenseImageService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHostedService<ImageEnrichmentHostedService>();
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(context, resetAdminCredentials: app.Environment.IsDevelopment());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var hasHttpsUrl = app.Urls.Any(u => u.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
if (!app.Environment.IsDevelopment() || hasHttpsUrl)
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseCors("FrontendDev");
}

// Use Session and Authentication
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Attribute-routed endpoints (e.g., /api/*)
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
