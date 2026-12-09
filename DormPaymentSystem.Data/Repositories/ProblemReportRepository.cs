using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Core.Interfaces.ProblemReports;
using DormPaymentSystem.Data.Data;
using Microsoft.EntityFrameworkCore;

namespace DormPaymentSystem.Data.Repositories
{
    public class ProblemReportRepository : IProblemReportRepository
    {
        private readonly DormPaymentDbContext _context;

        public ProblemReportRepository(DormPaymentDbContext context)
        {
            _context = context;
        }

        public async Task<ProblemReport> Create(ProblemReport report)
        {
            // BuildingId is filled by SaveChanges in the DbContext (IBuildingScoped)
            _context.ProblemReports.Add(report);
            await _context.SaveChangesAsync();
            return report;
        }

        public async Task<ProblemReport?> GetById(int id)
        {
            // no AsNoTracking here: the service may change this object and call Update
            return await _context.ProblemReports
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<List<ProblemReport>> GetByStudent(int studentId)
        {
            // read only -> AsNoTracking is faster
            return await _context.ProblemReports
                .AsNoTracking()
                .Where(r => r.StudentId == studentId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<(IEnumerable<ProblemReport> Items, int TotalCount)> GetAll(
            ReportStatus? status = null,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var query = _context.ProblemReports
                .AsNoTracking()
                .Include(r => r.Student)
                .AsQueryable();

            // filter only when the caller sends a status
            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            // count BEFORE Skip/Take, so the app knows how many pages exist
            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<ProblemReport> Update(ProblemReport report)
        {
            _context.ProblemReports.Update(report);
            await _context.SaveChangesAsync();
            return report;
        }

        public async Task<bool> ExistsOpenDuplicate(int studentId, string title)
        {
            return await _context.ProblemReports
                .AnyAsync(r => r.StudentId == studentId
                            && r.Title == title
                            && r.Status != ReportStatus.Resolved);
        }
    }
}
