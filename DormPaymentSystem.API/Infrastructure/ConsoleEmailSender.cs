using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Interfaces;

namespace DormPaymentSystem.API.Infrastructure
{
    public class ConsoleEmailSender : IEmailSender
    {

        private readonly ILogger<ConsoleEmailSender> _logger;
        public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
        {
            _logger = logger;
        }
        public Task SendAsync(string toEmail, string subject, string body)
        {

            _logger.LogInformation("Fake Email to {to} | {subject} | {body}", toEmail, subject, body);

            return Task.CompletedTask; 
        }
    }
}