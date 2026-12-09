using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.API.Controller.AuthController;
using DormPaymentSystem.API.requests.app.ReportProblem;
using DormPaymentSystem.Core.common;
using DormPaymentSystem.Core.Interfaces.ProblemReports;
using Microsoft.AspNetCore.Mvc;

namespace DormPaymentSystem.API.Controller.App
{

    public class MyProblemReportController : AppControllerBase
    {
        private readonly IProblemReportService _service;

        public MyProblemReportController(IProblemReportService service)
        {
            _service = service;
        }

        // POST api/app/MyProblemReport/create
        [HttpPost("create")]
        public async Task<IActionResult> Create(CreateProblemReportRequest req)
        {
            // studentId comes from the JWT, so a student can only report as himself
            var studentId = GetCurrentStudentId();

            var report = await _service.CreateAsync(studentId, req.Title, req.Description);

            return Ok(new Response<ProblemReportResponse>(new ProblemReportResponse(report)));
        }

        // GET api/app/MyProblemReport/my-reports
        [HttpGet("my-reports")]
        public async Task<IActionResult> GetMine()
        {
            var reports = await _service.GetByStudentAsync(GetCurrentStudentId());

            return Ok(new Response<IEnumerable<ProblemReportResponse>>(
                reports.Select(r => new ProblemReportResponse(r))));
        }

        // GET api/app/MyProblemReport/5
        // we pass the studentId, so the service hides other students' reports (404)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var report = await _service.GetByIdAsync(id, GetCurrentStudentId());
            return Ok(new Response<ProblemReportResponse>(new ProblemReportResponse(report)));
        }
        // POST api/app/MyProblemReport/5/image   (multipart/form-data, the file field is named "image")
        [HttpPost("{id:int}/image")]
        [RequestSizeLimit(6 * 1024 * 1024)] // hard limit for the whole request: bigger -> 413
        public async Task<IActionResult> UploadImage(int id, IFormFile image)
        {
            var studentId = GetCurrentStudentId();

            // i know the using keyword will call the IDispose() later to release the resources
            await using var stream = image.OpenReadStream();
            var report = await _service.UploadImageAsync(id, studentId, stream, image.FileName, image.Length);

            return Ok(new Response<ProblemReportResponse>(new ProblemReportResponse(report)));
        }
    }
}
