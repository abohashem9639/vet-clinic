using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Entities;
using VetClinic.Services;

namespace VetClinic.Areas.Vet.Controllers;

[Area("Vet")]
[Authorize(Roles = Roles.Veterinarian)]
public class ProfileController(UserManager<ApplicationUser> users, IVisitManager visits,
    IVeterinarianManager veterinarians, IScheduleManager schedule) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (users.GetUserId(User) is not { } userId ||
            await visits.GetVeterinarianIdAsync(userId) is not { } id ||
            await veterinarians.GetByIdAsync(id) is not { } vet ||
            await schedule.GetWeekAsync(id) is not { } week)
            return NotFound();

        return View((vet, week));
    }
}
