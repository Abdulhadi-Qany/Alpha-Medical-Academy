using AlphaMedicalAcademy.Server.Services.Analytics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize]
public sealed class AnalyticsController(AnalyticsService analytics) : ControllerBase
{
    [HttpGet("reports")]
    public IActionResult ListReports()
    {
        if (!IsAnalyst()) return Forbid();
        return Ok(AnalyticsCatalog.Reports.Select(r => new { key = r.Key, label = r.Label, group = r.Group }));
    }

    [HttpGet("{report}")]
    public async Task<IActionResult> GetReport(string report, [FromQuery] AnalyticsQuery query, CancellationToken cancellationToken)
    {
        if (!IsAnalyst()) return Forbid();
        try
        {
            var table = await analytics.GetAsync(report, query.ToFilter(), cancellationToken);
            Response.Headers.CacheControl = "no-store";
            return Ok(table);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("{report}/export")]
    public async Task<IActionResult> Export(string report, [FromQuery] string format = "csv",
        [FromQuery] AnalyticsQuery query = default!, CancellationToken cancellationToken = default)
    {
        if (!IsAnalyst()) return Forbid();
        ReportTable table;
        try
        {
            table = await analytics.GetAsync(report, (query ?? new AnalyticsQuery()).ToFilter(), cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }

        var safe = report.Replace("/", "-");
        return format.ToLowerInvariant() switch
        {
            "xlsx" => File(analytics.ExportExcel(table), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{safe}.xlsx"),
            "pdf" => File(analytics.ExportPdf(table), "application/pdf", $"{safe}.pdf"),
            _ => File(analytics.ExportCsv(table), "text/csv", $"{safe}.csv")
        };
    }

    private bool IsAnalyst() =>
        User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator")
        || User.IsInRole("AcademicManager") || User.IsInRole("FinanceOfficer");

    public sealed record AnalyticsQuery(
        DateTimeOffset? From = null,
        DateTimeOffset? To = null,
        Guid? DepartmentId = null,
        Guid? CourseId = null,
        Guid? InstructorProfileId = null,
        Guid? StudentId = null)
    {
        public AnalyticsFilter ToFilter() => new(From, To, DepartmentId, CourseId, InstructorProfileId, StudentId);
    }
}