using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Assignments;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Services;
using EduCheck.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>
/// Topshiriqlar va test holatlari (o'qituvchi tomoni). Bu endpointlar yashirin testlarni ham qaytaradi,
/// shuning uchun faqat fan o'qituvchisi va Admin uchun ochiq.
/// </summary>
[ApiController]
[Authorize(Policy = Policies.TeacherOrAdmin)]
[Route("api/v1/assignments")]
[Produces("application/json")]
public sealed class AssignmentsController(IAssignmentService assignments, ISubmissionService submissions) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AssignmentDto>> List([FromQuery] Guid? subjectId, [FromQuery] AssignmentStatus? status, CancellationToken ct) =>
        assignments.ListAsync(subjectId, status, User.ToActor(), ct);

    [HttpGet("{id:guid}")]
    public Task<AssignmentDto> Get(Guid id, CancellationToken ct) => assignments.GetAsync(id, User.ToActor(), ct);

    /// <summary>Topshiriq yaratish (qoralama holatida).</summary>
    [HttpPost]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AssignmentDto>> Create(SaveAssignmentRequest request, CancellationToken ct)
    {
        var assignment = await assignments.CreateAsync(request, User.ToActor(), ct);
        return CreatedAtAction(nameof(Get), new { id = assignment.Id }, assignment);
    }

    [HttpPut("{id:guid}")]
    public Task<AssignmentDto> Update(Guid id, SaveAssignmentRequest request, CancellationToken ct) =>
        assignments.UpdateAsync(id, request, User.ToActor(), ct);

    /// <summary>Faqat qoralamani o'chirish mumkin.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await assignments.DeleteAsync(id, User.ToActor(), ct);
        return NoContent();
    }

    /// <summary>E'lon qilish: kamida bitta test (shundan bittasi ochiq), bitta guruh va kelajakdagi muddat kerak.</summary>
    [HttpPost("{id:guid}/publish")]
    public Task<AssignmentDto> Publish(Guid id, CancellationToken ct) => assignments.PublishAsync(id, User.ToActor(), ct);

    [HttpPost("{id:guid}/close")]
    public Task<AssignmentDto> Close(Guid id, CancellationToken ct) => assignments.CloseAsync(id, User.ToActor(), ct);

    [HttpPost("{id:guid}/reopen")]
    public Task<AssignmentDto> Reopen(Guid id, CancellationToken ct) => assignments.ReopenAsync(id, User.ToActor(), ct);

    /// <summary>Topshiriqqa yuborilgan barcha urinishlar (eng yangisi birinchi).</summary>
    [HttpGet("{id:guid}/submissions")]
    public Task<IReadOnlyList<TeacherSubmissionDto>> ListSubmissions(Guid id, CancellationToken ct) =>
        submissions.ListForAssignmentAsync(id, User.ToActor(), ct);

    [HttpGet("{id:guid}/test-cases")]
    public Task<IReadOnlyList<TestCaseDto>> ListTestCases(Guid id, CancellationToken ct) =>
        assignments.ListTestCasesAsync(id, User.ToActor(), ct);

    [HttpPost("{id:guid}/test-cases")]
    [ProducesResponseType<TestCaseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TestCaseDto>> AddTestCase(Guid id, SaveTestCaseRequest request, CancellationToken ct)
    {
        var testCase = await assignments.AddTestCaseAsync(id, request, User.ToActor(), ct);
        return Created($"/api/v1/assignments/{id}/test-cases/{testCase.Id}", testCase);
    }

    [HttpPut("{id:guid}/test-cases/{testCaseId:guid}")]
    public Task<TestCaseDto> UpdateTestCase(Guid id, Guid testCaseId, SaveTestCaseRequest request, CancellationToken ct) =>
        assignments.UpdateTestCaseAsync(id, testCaseId, request, User.ToActor(), ct);

    [HttpDelete("{id:guid}/test-cases/{testCaseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTestCase(Guid id, Guid testCaseId, CancellationToken ct)
    {
        await assignments.DeleteTestCaseAsync(id, testCaseId, User.ToActor(), ct);
        return NoContent();
    }
}
