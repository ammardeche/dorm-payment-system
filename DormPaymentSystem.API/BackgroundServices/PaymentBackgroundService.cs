using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Jobs;

namespace DormPaymentSystem.API.BackgroundServices
{
    public class PaymentBackgroundService : BackgroundService
    {

        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<PaymentBackgroundService> _logger;

        public PaymentBackgroundService(
            IServiceScopeFactory serviceScopeFactory,
            ILogger<PaymentBackgroundService> logger
        )
        {
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
        }


        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceScopeFactory.CreateScope())
                    {
                        var job = scope.ServiceProvider.GetRequiredService<PaymentJob>();

                        await job.RunDailyAsync();
                    }
                }

                catch (Exception ex)
                {
                    _logger.LogError(ex, "Daily payment job failed");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }

        }


    }
}