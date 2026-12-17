using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(IReportManager reports, IClinicManager clinic) : Controller
{
    public async Task<IActionResult> Index() => View(await reports.GetAdminDashboardAsync());

    [HttpGet]
    public async Task<IActionResult> Hours()
    {
        var snapshot = await clinic.GetSnapshotAsync();
        return View(new ScheduleInput
        {
            Days = snapshot.Week.Select(d => new ScheduleDayInput
            {
                Day = d.Day, Works = !d.IsClosed,
                Start = d.IsClosed && d.Open == d.Close ? new TimeOnly(9, 0) : d.Open,
                End = d.IsClosed && d.Open == d.Close ? new TimeOnly(18, 0) : d.Close
            }).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hours(ScheduleInput input)
    {
        if (!ModelState.IsValid || input.Days.Count != 7 || input.Days.Any(d => !Enum.IsDefined(d.Day)))
            return BadRequest();
        var result = await clinic.SaveHoursAsync(input);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(input);
        }
        TempData["Success"] = "Klinik çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
