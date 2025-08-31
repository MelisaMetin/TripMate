using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TripMate.Data;
using TripMate.Enums;
using Microsoft.EntityFrameworkCore;

namespace TripMate.Services
{
    public class TripStatusUpdater : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TripStatusUpdater> _logger;

        public TripStatusUpdater(IServiceProvider serviceProvider, ILogger<TripStatusUpdater> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Trip status updater started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                        var tripsToUpdate = await dbContext.Trips
                            .Where(t => t.Status == TripStatus.Open && t.DepartureDateTime < DateTime.Now)
                            .ToListAsync();

                        foreach (var trip in tripsToUpdate)
                        {
                            trip.Status = TripStatus.Completed;
                        }

                        if (tripsToUpdate.Any())
                        {
                            await dbContext.SaveChangesAsync();
                            _logger.LogInformation($"{tripsToUpdate.Count} trips marked as Completed.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating trip statuses.");
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); 
            }

            _logger.LogInformation("Trip status updater stopped.");
        }
    }
}
