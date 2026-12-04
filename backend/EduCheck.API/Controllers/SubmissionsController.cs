using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Submissions;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Bitta urinish: talaba o'zinikini, fan o'qituvchisi va Admin hammasini ko'radi.</summary>
[ApiController]
[Authorize]
[Route("api/v1/submissions")]
[Produces("application/json")]
public sealed class SubmissionsController(ISubmissionService submissions) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public Task<SubmissionDetailsDto> Get(Guid id, CancellationToken ct) => submissions.GetAsync(id, User.ToActor(), ct);
}
