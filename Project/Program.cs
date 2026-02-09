using TexasFlip.Hubs;
using TexasFlip.Services;
using TexasFlip.BackgroundServices;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddSignalR();
builder.Services.AddSingleton<GameService>();
builder.Services.AddHostedService<GameTimerService>();

// Add CORS for development (adjust for production)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors();

app.MapHub<GameHub>("/gameHub");

app.MapFallbackToFile("index.html");

app.Run();
