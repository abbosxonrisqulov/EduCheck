using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Similarity;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>
/// Kod o'xshashligini aniqlash. Natija o'qituvchi tekshiruvi uchun signal: avtomatik ayblov ham, ball o'zgarishi ham yo'q.
/// </summary>
[ApiController]
[Authorize(Policy = Policies.TeacherOrAdmin)]
[Route("api/v1/assignments/{id:guid}/similarity")]
[Produces("application/json")]
public sealed class SimilarityController(ISimilarityService similarity) : ControllerBase
{
    /// <summary>O'xshash yechimlar juftliklari. minSimilarity: foizda (standart 60).</summary>
    [HttpGet]
    public Task<SimilarityReportDto> Report(Guid id, [FromQuery] decimal? minSimilarity, CancellationToken ct) =>
        similarity.GetReportAsync(id, minSimilarity, User.ToActor(), ct);

    /// <summary>Ikki yechimni yonma-yon solishtirish (mos kelgan qatorlar bilan).</summary>
    [HttpGet("compare")]
    public Task<SimilarityComparisonDto> Compare(Guid id, [FromQuery] Guid first, [FromQuery] Guid second, CancellationToken ct) =>
        similarity.CompareAsync(id, first, second, User.ToActor(), ct);
}
