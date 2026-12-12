using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Controllers.Api;

[ApiController, Route("api/reports"), Authorize(Roles = Roles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ReportsController(IReportManager reports) : ControllerBase
{
    [HttpGet("services")]
    public async Task<ActionResult<List<ServiceReportRow>>> Services(
        [FromQuery, Required] DateOnly? from, [FromQuery, Required] DateOnly? to)
    {
        if (from > to)
            return Problem(statusCode: 400, detail: "Başlangıç tarihi bitişten sonra olamaz.");

        return Ok(await reports.GetServiceReportAsync(from!.Value, to!.Value));
    }
}
