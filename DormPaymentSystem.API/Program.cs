using System.Text.Json.Serialization;
using DormPaymentSystem.API.Configurations;
using DormPaymentSystem.API.Infrastructure;
using DormPaymentSystem.API.Middleware;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Data.Data;
using DormPaymentSystem.Data.Seeders;
using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.FileProviders;


var builder = WebApplication.CreateBuilder(args);

// Controllers + JSON
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Services

builder.Services.AddOpenApi();
builder.Services.AddApplicationService();
builder.Services.AddAuthenticationConfiguration(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddDataConfiguration(builder.Configuration);
// ✅ CORS (INLINE — no mystery method)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200", "http://localhost:8100") // Angular app
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials(); // only if using cookies/auth
    });
});

var uploadsRoot = Path.Combine(builder.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploadsRoot);
builder.Services.AddSingleton<IImageStorage>(new LocalImageStorage(uploadsRoot));
var app = builder.Build();





// Seed admin
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var userManager = services.GetRequiredService<UserManager<User>>();
    var context = services.GetRequiredService<DormPaymentDbContext>();
    await AdminSeeder.SeedAdmin(userManager, context);
}

// Dev tools
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
// serve the files at /uploads

// idont understand what that do
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

// Middleware pipeline (ORDER MATTERS ⚠️)
app.UseMiddleware<ExceptionHandlerMiddleware>();

// ❗ IMPORTANT: Keep this, but frontend MUST use HTTPS
// app.UseHttpsRedirection();

// ✅ CORS MUST be before auth
app.UseCors("AllowAngular");

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<BuildingContextMiddleware>();

app.MapControllers();

app.Run();