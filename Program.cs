using FireDetectionWebApp.Models;
using FireDetectionWebApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddRazorPages();
builder.Services.AddControllers();

// Configure detection settings from appsettings.json
builder.Services.Configure<DetectionSettings>(
    builder.Configuration.GetSection("DetectionSettings"));

// Register application services - using Roboflow Cloud API
builder.Services.AddSingleton<IFireDetectionService, RoboflowApiFireDetectionService>();

builder.Services.AddSingleton<JobStorageService>();
builder.Services.AddSingleton<TwilioCallService>(); // Add Twilio service
builder.Services.AddScoped<VideoProcessingService>();
builder.Services.AddScoped<AlertService>();
builder.Services.AddHttpClient(); // For AlertService

// Register background service for video processing
builder.Services.AddHostedService<VideoProcessingBackgroundService>();

// Add Swagger for API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Fire Detection API",
        Version = "v1",
        Description = "API for uploading videos and detecting fire using Roboflow AI"
    });
});

// Configure Kestrel for large file uploads
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 524_288_000; // 500 MB
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Fire Detection API v1");
        c.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

// Ensure required folders exist
var uploadFolder = builder.Configuration["DetectionSettings:UploadFolder"] ?? "Uploads";
var detectionFolder = builder.Configuration["DetectionSettings:DetectionFolder"] ?? "Detections";

Directory.CreateDirectory(uploadFolder);
Directory.CreateDirectory(detectionFolder);

// Log startup information
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("🔥 Fire Detection Web Application Started");
logger.LogInformation("🌐 Using Roboflow Cloud API for fire detection");
logger.LogInformation("📁 Upload folder: {UploadFolder}", Path.GetFullPath(uploadFolder));
logger.LogInformation("📁 Detection folder: {DetectionFolder}", Path.GetFullPath(detectionFolder));

logger.LogInformation("🌐 Dashboard: https://localhost:{Port}", 
    builder.Configuration["ASPNETCORE_HTTPS_PORT"] ?? "7001");
logger.LogInformation("📚 Swagger UI: https://localhost:{Port}/swagger", 
    builder.Configuration["ASPNETCORE_HTTPS_PORT"] ?? "7001");

app.Run();
