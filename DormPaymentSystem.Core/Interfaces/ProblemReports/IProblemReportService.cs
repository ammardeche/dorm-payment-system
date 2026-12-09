using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.Core.Interfaces.ProblemReports
{
    public interface IProblemReportService
    {
        // imagePath is optional: the report must work without a photo
        Task<ProblemReport> CreateAsync(
            int studentId,
            string title,
            string description,
            string? imagePath = null);

        // studentId = null -> staff (can see everything)
        // studentId has a value -> a student; he may read only HIS report
        Task<ProblemReport> GetByIdAsync(int id, int? studentId = null);

        Task<List<ProblemReport>> GetByStudentAsync(int studentId);

        // staff list with filter + pagination
        Task<(IEnumerable<ProblemReport> Items, int TotalCount)> GetAllAsync(
            ReportStatus? status = null,
            int pageIndex = 1,
            int pageSize = 10);

        // the service checks the allowed moves, then calls the repository Update
        Task<ProblemReport> ChangeStatusAsync(int id, ReportStatus newStatus);
        Task<ProblemReport> UploadImageAsync(int reportId, int studentId, Stream content, string fileName, long length);

    }
}