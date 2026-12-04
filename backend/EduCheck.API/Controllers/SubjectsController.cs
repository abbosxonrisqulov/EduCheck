using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Subjects;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Fanlar. O'qituvchi faqat o'z fanlarini, Admin hammasini boshqaradi.</summary>
[ApiController]
[Authorize(Policy = Policies.TeacherOrAdmin)]
[Route("api/v1/subjects")]
[Produces("application/json")]
public sealed class SubjectsController(ISubjectService subjects) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<SubjectDto>> List(CancellationToken ct) => subjects.ListAsync(User.ToActor(), ct);

    [HttpGet("{id:guid}")]
    public Task<SubjectDto> Get(Guid id, CancellationToken ct) => subjects.GetAsync(id, User.ToActor(), ct);

    /// <summary>Fan yaratish. Admin <c>teacherId</c> ni beradi; o'qituvchi yaratgan fan unga biriktiriladi.</summary>
    [HttpPost]
    [ProducesResponseType<SubjectDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubjectDto>> Create(SaveSubjectRequest request, CancellationToken ct)
    {
        var subject = await subjects.CreateAsync(request, User.ToActor(), ct);
        return CreatedAtAction(nameof(Get), new { id = subject.Id }, subject);
    }

    [HttpPut("{id:guid}")]
    public Task<SubjectDto> Update(Guid id, SaveSubjectRequest request, CancellationToken ct) =>
        subjects.UpdateAsync(id, request, User.ToActor(), ct);

    /// <summary>Fanni o'chirish. Fanda topshiriq bo'lsa 409.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await subjects.DeleteAsync(id, User.ToActor(), ct);
        return NoContent();
    }
}
