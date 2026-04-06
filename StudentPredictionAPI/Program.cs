using Microsoft.Extensions.ML;
using Serilog;
using StudentPredictionAPI.ML;
using StudentPredictionAPI.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using StudentPredictionAPI.Data;
using Microsoft.EntityFrameworkCore;

// ── Serilog Bootstrap Logger (captures startup errors) ──
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        path: "Logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "Logs/errors-.txt",
        rollingInterval: RollingInterval.Day,
        restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Error,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting StudentPredictionAPI...");

    var builder = WebApplication.CreateBuilder(args);

    // 🔌 Replace default logging with Serilog
    builder.Host.UseSerilog();

    // ── Database Setup ──
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));

    // ── ML.NET Setup ──
    var mlModelPath = Path.Combine(builder.Environment.ContentRootPath, "ML", "MLModel.zip");
    if (!File.Exists(mlModelPath))
    {
        Log.Information("MLModel.zip not found. Training model...");
        var dataPath = Path.Combine(builder.Environment.ContentRootPath, "Data", "student-data.csv");
        var trainer = new ModelTrainer();
        trainer.TrainAndSave(dataPath, mlModelPath);
    }
    else
    {
        Log.Information("ML model loaded from {ModelPath}", mlModelPath);
    }

    // Add PredictionEnginePool to Dependency Injection
    builder.Services.AddPredictionEnginePool<StudentData, StudentPrediction>().FromFile(mlModelPath);

    // Add services to the container.
    builder.Services.AddControllersWithViews();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    // 🛡️ Authentication Setup
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        });

    var app = builder.Build();

  
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
    }

    // ── Serilog Request Logging Middleware ──
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}");

    Log.Information("StudentPredictionAPI is ready and listening");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
