using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.requests.app.ReportProblem
{
    public class ChangeReportStatusRequest
    {
        // EnumDataType: a number like 99 is rejected with 400
        [Required]
        [EnumDataType(typeof(ReportStatus))]
        public ReportStatus Status { get; set; }
    }
}