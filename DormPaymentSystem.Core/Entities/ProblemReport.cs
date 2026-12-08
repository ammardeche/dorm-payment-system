using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.Core.Entities
{
    public class ProblemReport
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;

        public ReportStatus Status { get; set; } = ReportStatus.Open;

        // We store only the PATH of the image, never the image in the database.
        // null = the student sent no photo.
        public string? ImagePath { get; set; }

        // stored timestamps are UTC (see DormTime rule)
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // who reports the problem
        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public int BuildingId { get; set; }
        public Building Building { get; set; } = null!;

        // soft delete, same as Payment
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

    }
}