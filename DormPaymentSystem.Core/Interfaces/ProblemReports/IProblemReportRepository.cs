using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.Core.Interfaces.ProblemReports
{
    public interface IProblemReportRepository
    {

        Task<ProblemReport> Create(ProblemReport report);

        // returns null when the report does not exist (the SERVICE decides what to do)
        Task<ProblemReport?> GetById(int id);

        // one student's reports, newest first
        Task<List<ProblemReport>> GetByStudent(int studentId);

        // staff list: optional status filter + pagination
        Task<(IEnumerable<ProblemReport> Items, int TotalCount)> GetAll(
            ReportStatus? status = null,
            int pageIndex = 1,
            int pageSize = 10);

        Task<ProblemReport> Update(ProblemReport report);

        // true if this student already has an UNFINISHED report with the same title
        Task<bool> ExistsOpenDuplicate(int studentId, string title);
    }
}