using TexasFlip.Services;

namespace TexasFlip.BackgroundServices;

public class GameTimerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GameTimerService> _logger;

    public GameTimerService(IServiceProvider serviceProvider, ILogger<GameTimerService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Game Timer Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
                    gameService.CheckTimeout();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Game Timer Service");
            }

            await Task.Delay(1000, stoppingToken); // Check every second
        }

        _logger.LogInformation("Game Timer Service is stopping.");
    }
}
