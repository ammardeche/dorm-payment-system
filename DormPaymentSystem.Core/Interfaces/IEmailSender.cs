using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.Core.Interfaces
{
    public interface IEmailSender
    {

        Task SendAsync(string toEmail, string subject, string body);



    }
}