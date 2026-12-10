using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.API.Middleware;
using DormPaymentSystem.API.requests.app.ReportProblem;
using DormPaymentSystem.Core.common;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces.ProblemReports;
using Microsoft.AspNetCore.Mvc;

namespace DormPaymentSystem.API.Controller.Admin
{

    // [RequireBuilding] is required: without it the middleware never sets BuildingId,
    // the query filter sees null and returns the reports of ALL buildings to any staff member.
    [RequireBuilding]
    public class ProblemReportController : AdminControllerBase
    {
        private readonly IProblemReportService _service;

        public ProblemReportController(IProblemReportService service)
        {
            _service = service;
        }

        // GET api/admin/ProblemReport/get-all?status=0&pageIndex=1&pageSize=10
        [HttpGet("get-all")]
        public async Task<IActionResult> GetAll(
            [FromQuery] ReportStatus? status,
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10)
        {
            var (items, totalCount) = await _service.GetAllAsync(status, pageIndex, pageSize);

            var pagination = new Pagination(pageSize, pageIndex, totalCount);

            return Ok(new Response<IEnumerable<ProblemReportResponse>>(
                items.Select(r => new ProblemReportResponse(r)),
                pagination));
        }

        // GET api/admin/ProblemReport/5   (no studentId -> staff can read any report)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var report = await _service.GetByIdAsync(id);
            return Ok(new Response<ProblemReportResponse>(new ProblemReportResponse(report)));
        }

        // PUT api/admin/ProblemReport/change-status/5
        [HttpPut("change-status/{id:int}")]
        public async Task<IActionResult> ChangeStatus(int id, ChangeReportStatusRequest req)
        {
            var report = await _service.ChangeStatusAsync(id, req.Status);
            return Ok(new Response<ProblemReportResponse>(new ProblemReportResponse(report)));
        }
    }
}
