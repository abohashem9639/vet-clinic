using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(IReportManager reports) : Controller
{
    public async Task<IActionResult> Index() => View(await reports.GetDashboardStatsAsync());
}
