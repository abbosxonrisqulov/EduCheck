using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Gamification;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Gamifikatsiya: talabaning yutuqlari, darajasi va nishonlari.</summary>
[ApiController]
[Authorize(Policy = Policies.StudentOnly)]
[Route("api/v1/gamification")]
[Produces("application/json")]
public sealed class GamificationController(IGamificationService gamification) : ControllerBase
{
    [HttpGet("me")]
    public Task<GamificationDto> Me(CancellationToken ct) => gamification.GetStudentAsync(User.GetRequiredUserId(), ct);
}
