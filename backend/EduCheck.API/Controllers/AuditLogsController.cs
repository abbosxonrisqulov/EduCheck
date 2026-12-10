using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Audit;
using EduCheck.Application.DTOs.Users;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Audit jurnali: kim, qachon, nima qildi (faqat administrator, faqat o'qish).</summary>
[ApiController]
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/v1/audit-logs")]
[Produces("application/json")]
public sealed class AuditLogsController(IAuditService audit) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<AuditLogDto>> List(
        [FromQuery] Guid? userId, [FromQuery] string? action, [FromQuery] Guid? entityId,
        [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default) =>
        audit.ListAsync(new AuditLogFilter(userId, action, entityId, fromUtc?.ToUniversalTime(), toUtc?.ToUniversalTime()), page, pageSize, ct);
}
