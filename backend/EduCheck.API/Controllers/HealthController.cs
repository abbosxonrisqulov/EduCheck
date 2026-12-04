using Microsoft.AspNetCore.Authorization;
using EduCheck.Application.DTOs;
using EduCheck.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

[ApiController]
[Route("api/v1/health")]
[Produces("application/json")]
[AllowAnonymous]
public sealed class HealthController(IHealthService healthService) : ControllerBase
{
    /// <summary>API ishlayotganini tekshiradi (liveness).</summary>
    [HttpGet]
    [ProducesResponseType<HealthStatusDto>(StatusCodes.Status200OK)]
    public ActionResult<HealthStatusDto> Get() => Ok(healthService.GetStatus());
}
