using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Ai;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduCheck.API.Controllers;

/// <summary>Bitta urinish: talaba o'zinikini, fan o'qituvchisi va Admin hammasini ko'radi.</summary>
[ApiController]
[Authorize]
[Route("api/v1/submissions")]
[Produces("application/json")]
public sealed class SubmissionsController(ISubmissionService submissions, IAiFeedbackService aiFeedback) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public Task<SubmissionDetailsDto> Get(Guid id, CancellationToken ct) => submissions.GetAsync(id, User.ToActor(), ct);

    /// <summary>O'qituvchi bahoni qo'lda o'zgartiradi (izoh bilan). overrideScore=null avtomatik ballni qaytaradi.</summary>
    [HttpPut("{id:guid}/grade")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<SubmissionDetailsDto> OverrideGrade(Guid id, OverrideGradeRequest request, CancellationToken ct) =>
        submissions.OverrideGradeAsync(id, request, User.ToActor(), ct);

    /// <summary>Qayta tekshirish (masalan, sandbox xatosidan keyin).</summary>
    [HttpPost("{id:guid}/regrade")]
    [Authorize(Policy = Policies.TeacherOrAdmin)]
    public Task<SubmissionDetailsDto> Regrade(Guid id, CancellationToken ct) =>
        submissions.RegradeAsync(id, User.ToActor(), ct);

    /// <summary>Urinish bo'yicha AI tushuntirishlari va yangi so'rov yuborish mumkinligi.</summary>
    [HttpGet("{id:guid}/ai-feedback")]
    public Task<AiFeedbackListDto> ListAiFeedback(Guid id, CancellationToken ct) => aiFeedback.ListAsync(id, User.ToActor(), ct);

    /// <summary>AI tushuntirishini so'rash (navbatga qo'yiladi, 202). Bahoga ta'sir qilmaydi.</summary>
    [HttpPost("{id:guid}/ai-feedback")]
    [EnableRateLimiting(Extensions.AuthExtensions.RunRateLimitPolicy)]
    [ProducesResponseType<AiFeedbackDto>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RequestAiFeedback(Guid id, RequestAiFeedbackRequest request, CancellationToken ct) =>
        Accepted(await aiFeedback.RequestAsync(id, request, User.ToActor(), ct));
}
