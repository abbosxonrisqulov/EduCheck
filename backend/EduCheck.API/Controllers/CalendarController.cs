using EduCheck.API.Authorization;
using EduCheck.Application.DTOs.Calendar;
using EduCheck.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Controllers;

/// <summary>Dars va topshiriqlar kalendari: muddatlar, darslar, imtihonlar va eslatmalar.</summary>
[ApiController]
[Authorize]
[Route("api/v1/calendar")]
[Produces("application/json")]
public sealed class CalendarController(ICalendarService calendar) : ControllerBase
{
    /// <summary>[from; to) oralig'idagi elementlar (standart: joriy oy, ko'pi bilan 100 kun).</summary>
    [HttpGet]
    public Task<IReadOnlyList<CalendarItemDto>> List([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct) =>
        calendar.ListAsync(from, to, User.ToActor(), ct);

    [HttpPost("events")]
    [ProducesResponseType<CalendarEventDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CalendarEventDto>> Create(SaveCalendarEventRequest request, CancellationToken ct)
    {
        var created = await calendar.CreateAsync(request, User.ToActor(), ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("events/{id:guid}")]
    public Task<CalendarEventDto> Update(Guid id, SaveCalendarEventRequest request, CancellationToken ct) =>
        calendar.UpdateAsync(id, request, User.ToActor(), ct);

    [HttpDelete("events/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await calendar.DeleteAsync(id, User.ToActor(), ct);
        return NoContent();
    }
}
