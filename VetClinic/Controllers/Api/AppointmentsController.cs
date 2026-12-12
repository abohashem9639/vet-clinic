using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

[ApiController, Route("api/appointments"), Authorize(Roles = Roles.Member)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AppointmentsController(IAppointmentManager appointments, UserManager<ApplicationUser> users) : ControllerBase
{
    private string OwnerId => users.GetUserId(User)!;

    [HttpGet]
    public Task<List<AppointmentRow>> List() => appointments.ListForOwnerAsync(OwnerId);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentRow>> Get(int id)
    {
        var row = (await appointments.ListForOwnerAsync(OwnerId, appointmentId: id)).SingleOrDefault();
        return row is null ? NotFound() : Ok(row);
    }

    [HttpGet("csrf")]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery) =>
        Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] BookingInput input)
    {
        if (input.StartTime!.Value.Kind != DateTimeKind.Unspecified)
            return Problem(statusCode: 400, detail: "Saati Türkiye yerel saatiyle, saat dilimi eki olmadan girin.");

        var result = await appointments.BookAsync(OwnerId, input);
        if (result.NotFound) return NotFound();
        if (!result.Succeeded) return Problem(statusCode: 400, detail: result.Error);

        var created = new { id = result.Value, status = AppointmentStatus.Pending };
        return CreatedAtAction(nameof(Get), new { id = result.Value }, created);
    }
}
