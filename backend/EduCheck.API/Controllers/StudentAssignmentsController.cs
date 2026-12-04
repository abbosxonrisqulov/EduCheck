using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>
/// Talaba kabineti: unga berilgan topshiriqlar va yechim yuborish.
/// Yashirin testlar bu yerdan hech qachon qaytarilmaydi (faqat soni).
/// </summary>
[ApiController]
[Authorize(Policy = Policies.StudentOnly)]
[Route("api/v1/student/assignments")]
[Produces("application/json")]
public sealed class StudentAssignmentsController(ISubmissionService submissions) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<StudentAssignmentDto>> List(CancellationToken ct) =>
        submissions.ListMyAssignmentsAsync(User.GetRequiredUserId(), ct);

    /// <summary>Topshiriq sharti, namunaviy testlar va yuborish mumkinligi.</summary>
    [HttpGet("{id:guid}")]
    public Task<StudentAssignmentDetailsDto> Get(Guid id, CancellationToken ct) =>
        submissions.GetMyAssignmentAsync(id, User.GetRequiredUserId(), ct);

    [HttpGet("{id:guid}/submissions")]
    public Task<IReadOnlyList<SubmissionSummaryDto>> ListSubmissions(Guid id, CancellationToken ct) =>
        submissions.ListMySubmissionsAsync(id, User.GetRequiredUserId(), ct);

    /// <summary>Yechim yuborish. Urinish navbatga qo'yiladi va keyin sandbox'da tekshiriladi.</summary>
    [HttpPost("{id:guid}/submissions")]
    [ProducesResponseType<SubmissionSummaryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubmissionSummaryDto>> Submit(Guid id, CreateSubmissionRequest request, CancellationToken ct)
    {
        var submission = await submissions.SubmitAsync(id, User.GetRequiredUserId(), request.SourceCode, ct);
        return Created($"/api/v1/submissions/{submission.Id}", submission);
    }
}
