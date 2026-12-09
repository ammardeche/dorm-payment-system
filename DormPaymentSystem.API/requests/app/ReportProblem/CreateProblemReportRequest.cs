using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.API.requests.app.ReportProblem
{
    public class CreateProblemReportRequest
    {
        // same limits as the service and the DbContext
        [Required]
        [StringLength(150, MinimumLength = 1)]
        public string Title { get; set; } = null!;

        [Required]
        [StringLength(2000, MinimumLength = 1)]
        public string Description { get; set; } = null!;

        // No StudentId and no ImagePath here:
        //  - the student id comes from the token (a student must not report for someone else)
        //  - the image path will be created by the server in the upload step
    }
}