using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Analytics;
using EduCheck.Application.DTOs.Statistics;
using EduCheck.Application.Interfaces.Reports;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Statistika, reyting va hisobotlarni eksport qilish (Excel, PDF).</summary>
[ApiController]
[Authorize]
[Route("api/v1/statistics")]
[Produces("application/json")]
public sealed class StatisticsController(IStatisticsService statistics, IAnalyticsService analytics) : ControllerBase
{
    /// <summary>Umumiy ko'rsatkichlar (Redis'da 60 soniya keshlanadi).</summary>
    [HttpGet("overview")]
    [Authorize(Policy = Policies.AdminOnly)]
    public Task<OverviewDto> Overview(CancellationToken ct) => statistics.GetOverviewAsync(ct);

    /// <summary>Talabaning o'z natijalari va guruhdagi o'rni.</summary>
    [HttpGet("me")]
    [Authorize(Policy = Policies.StudentOnly)]
    public Task<StudentStatisticsDto> Me(CancellationToken ct) => statistics.GetStudentAsync(User.GetRequiredUserId(), ct);

    /// <summary>
    /// Kengaytirilgan analitika: mavzular bo'yicha xatolar, topshiriq va testlar qiyinligi, guruhlarning umumiy natijasi.
    /// </summary>
    [HttpGet("analytics")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<AnalyticsDto> Analytics([FromQuery] Guid? groupId, [FromQuery] Guid? subjectId, CancellationToken ct) =>
        analytics.GetAsync(new AnalyticsFilter(groupId, subjectId), User.ToActor(), ct);

    [HttpGet("assignments/{id:guid}")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<AssignmentStatisticsDto> Assignment(Guid id, CancellationToken ct) => statistics.GetAssignmentAsync(id, User.ToActor(), ct);

    [HttpGet("assignments/{id:guid}/grades")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<AssignmentGradesDto> AssignmentGrades(Guid id, CancellationToken ct) =>
        statistics.GetAssignmentGradesAsync(id, User.ToActor(), ct);

    /// <summary>Baholar varag'i: format = xlsx yoki pdf.</summary>
    [HttpGet("assignments/{id:guid}/grades/export")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/pdf")]
    public async Task<IActionResult> ExportAssignmentGrades(Guid id, [FromQuery] ReportFormat format = ReportFormat.Xlsx, CancellationToken ct = default) =>
        ToFile(await statistics.ExportAssignmentGradesAsync(id, format, User.ToActor(), ct));

    [HttpGet("groups/{id:guid}/rating")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<GroupRatingDto> GroupRating(Guid id, [FromQuery] Guid? subjectId, CancellationToken ct) =>
        statistics.GetGroupRatingAsync(id, subjectId, User.ToActor(), ct);

    [HttpGet("groups/{id:guid}/rating/export")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/pdf")]
    public async Task<IActionResult> ExportGroupRating(Guid id, [FromQuery] Guid? subjectId, [FromQuery] ReportFormat format = ReportFormat.Xlsx,
        CancellationToken ct = default) =>
        ToFile(await statistics.ExportGroupRatingAsync(id, subjectId, format, User.ToActor(), ct));

    private FileContentResult ToFile(ReportFile file) => File(file.Content, file.ContentType, file.FileName);
}
