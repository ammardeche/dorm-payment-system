using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.requests.app.ReportProblem
{
    public class ProblemReportResponse
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public ReportStatus Status { get; set; }
        public string? ImagePath { get; set; }
        public string? ImageUrl {get;set;}
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int StudentId { get; set; }

        // null when the repository did not load the student (for example right after Create)
        public string? StudentName { get; set; }

        public ProblemReportResponse(ProblemReport r)
        {
            ImageUrl = r.ImagePath == null ? null : "/uploads/" + r.ImagePath;
            Id = r.Id;
            Title = r.Title;
            Description = r.Description;
            Status = r.Status;
            ImagePath = r.ImagePath;
            CreatedAt = r.CreatedAt;
            UpdatedAt = r.UpdatedAt;
            StudentId = r.StudentId;
            StudentName = r.Student == null ? null : $"{r.Student.FirstName} {r.Student.LastName}";
        }
    }
}