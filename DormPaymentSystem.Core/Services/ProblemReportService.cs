using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces.ProblemReports;
using DormPaymentSystem.Data.Interfaces;
using static DormPaymentSystem.Core.Exceptions.AppException;

namespace DormPaymentSystem.Core.Services
{
    public class ProblemReportService : IProblemReportService
    {
        // limits are the same as in the DbContext (HasMaxLength)
        private const int MaxTitleLength = 150;
        private const int MaxDescriptionLength = 2000;
        private const int MaxPageSize = 50;

        // The allowed moves. Everything that is not in this table is forbidden.
        // Resolved -> Open exists because the student can say "it is not fixed".
        private static readonly Dictionary<ReportStatus, ReportStatus[]> AllowedMoves = new()
        {
            [ReportStatus.Open] = new[] { ReportStatus.InProgress },
            [ReportStatus.InProgress] = new[] { ReportStatus.Resolved },
            [ReportStatus.Resolved] = new[] { ReportStatus.Open }
        };

        private readonly IProblemReportRepository _problemRepository;
        private readonly IStudentRepository _studentRepository;
        public ProblemReportService(
            IProblemReportRepository problemReportRepository,
            IStudentRepository studentRepository
            )
        {
            _problemRepository = problemReportRepository;
            _studentRepository = studentRepository;
        }

        public async Task<ProblemReport> CreateAsync(
            int studentId,
            string title,
            string description,
            string? imagePath = null)
        {
            // Trim: "  Shower  " and "Shower" are the same report.
            // The null check comes first, because Trim() on null would crash.
            title = title?.Trim() ?? "";
            description = description?.Trim() ?? "";

            if (title.Length == 0)
                throw new AppValidationException("Title is required.");

            if (title.Length > MaxTitleLength)
                throw new AppValidationException($"Title must be at most {MaxTitleLength} characters.");

            if (description.Length == 0)
                throw new AppValidationException("Description is required.");

            if (description.Length > MaxDescriptionLength)
                throw new AppValidationException($"Description must be at most {MaxDescriptionLength} characters.");

            var student = await _studentRepository.GetStudentById(studentId);

            if (student == null)
            {
                throw new AppNotFoundException($"Student {studentId} was not found.");
            }


            // The image is optional, so we do not check it.

            // Same student + same title + not finished = most likely a double tap.
            if (await _problemRepository.ExistsOpenDuplicate(studentId, title))
                throw new AppConflictException("You already sent this report and it is not finished yet.");

            var report = new ProblemReport
            {
                Title = title,
                Description = description,
                StudentId = studentId,
                ImagePath = imagePath,
                Status = ReportStatus.Open,
                BuildingId = student.BuildingId
                // BuildingId and CreatedAt are filled automatically
                // (DbContext SaveChanges and the entity default, both UTC).
            };

            return await _problemRepository.Create(report);
        }

        public async Task<ProblemReport> GetByIdAsync(int id, int? studentId = null)
        {
            // The repository returns null when nothing is found. We decide what that means.
            var report = await _problemRepository.GetById(id);

            // A student may read only HIS report. For another student's report we answer
            // "not found" (not "forbidden"), so he cannot learn that the report exists.
            if (report == null || (studentId.HasValue && report.StudentId != studentId.Value))
                throw new AppNotFoundException($"Report {id} was not found.");

            return report;
        }

        public async Task<List<ProblemReport>> GetByStudentAsync(int studentId)
        {
            // No reports is not an error. We just return an empty list.
            return await _problemRepository.GetByStudent(studentId);
        }

        public async Task<(IEnumerable<ProblemReport> Items, int TotalCount)> GetAllAsync(
            ReportStatus? status = null,
            int pageIndex = 1,
            int pageSize = 10)
        {
            // Protect the database from page 0 or 100000 rows in one request.
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > MaxPageSize) pageSize = MaxPageSize;

            return await _problemRepository.GetAll(status, pageIndex, pageSize);
        }

        public async Task<ProblemReport> ChangeStatusAsync(int id, ReportStatus newStatus)
        {
            var report = await _problemRepository.GetById(id);
            if (report == null)
                throw new AppNotFoundException($"Report {id} was not found.");

            if (!AllowedMoves[report.Status].Contains(newStatus))
                throw new AppConflictException(
                    $"A report cannot move from {report.Status} to {newStatus}.");

            report.Status = newStatus;
            report.UpdatedAt = DateTime.UtcNow; // stored timestamp = UTC

            return await _problemRepository.Update(report);
        }
    }
} 






// resolved  == open 