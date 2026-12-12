using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Models.Entities;
using VetClinic.Models.ViewModels;
using VetClinic.Services;

namespace VetClinic.Areas.Vet.Controllers;

/// <summary>
/// Hekim paneli: hekim yalnızca kendisine alınan randevuları görür, onaylar/reddeder ve muayene notu girer.
/// Hekim kimliği oturumdan bulunur; başka hekimin randevusu 404 döner.
/// </summary>
[Area("Vet")]
[Authorize(Roles = Roles.Veterinarian)]
public class AppointmentsController(IVisitManager visits, UserManager<ApplicationUser> users) : Controller
{
    private static readonly Dictionary<string, VisitFilter> Tabs = new()
    {
        ["bekleyen"] = VisitFilter.Pending,
        ["bugun"] = VisitFilter.Today,
        ["yaklasan"] = VisitFilter.Upcoming,
        ["gecmis"] = VisitFilter.Past
    };

    public async Task<IActionResult> Index(string? durum)
    {
        if (await VetIdAsync() is not { } vet)
            return Forbid();

        var filter = Tabs.GetValueOrDefault(durum ?? "", VisitFilter.Pending);
        ViewBag.Filter = filter;
        ViewBag.Tabs = Tabs;
        ViewBag.Counts = await visits.CountAsync(vet);
        return View(await visits.ListAsync(vet, filter));
    }

    public async Task<IActionResult> Details(int id)
    {
        if (await VetIdAsync() is not { } vet)
            return Forbid();

        var a = await visits.FindAsync(id, vet);
        if (a is null)
            return NotFound();
        return View(new VisitDetailsViewModel(a, new RejectInput(), new ExaminationInput { Note = a.ExaminationNote ?? "" }, DateTime.Now));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        if (await VetIdAsync() is not { } vet)
            return Forbid();

        var result = await visits.ApproveAsync(id, vet);
        if (result.NotFound)
            return NotFound();
        Flash(result, "Randevu onaylandı; üye randevularında \"Onaylandı\" olarak görür.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, [Bind(Prefix = nameof(VisitDetailsViewModel.Reject))] RejectInput input)
    {
        if (await VetIdAsync() is not { } vet)
            return Forbid();

        if (ModelState.IsValid)
        {
            var result = await visits.RejectAsync(id, vet, input);
            if (result.NotFound)
                return NotFound();
            Flash(result, "Randevu reddedildi; saat yeniden boşa çıktı.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return await Redisplay(id, vet, reject: input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, [Bind(Prefix = nameof(VisitDetailsViewModel.Exam))] ExaminationInput input)
    {
        if (await VetIdAsync() is not { } vet)
            return Forbid();

        if (ModelState.IsValid)
        {
            var result = await visits.CompleteAsync(id, vet, input);
            if (result.NotFound)
                return NotFound();
            Flash(result, "Muayene notu kaydedildi; randevu tamamlandı.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return await Redisplay(id, vet, exam: input);
    }

    private async Task<int?> VetIdAsync() => await visits.GetVeterinarianIdAsync(users.GetUserId(User)!);

    private void Flash(OperationResult result, string success)
    {
        if (result.Succeeded) TempData["Success"] = success;
        else TempData["Error"] = result.Error;
    }

    /// <summary>Doğrulama hatasında sayfa, girilen metinle yeniden gösterilir.</summary>
    private async Task<IActionResult> Redisplay(int id, int vet, RejectInput? reject = null, ExaminationInput? exam = null)
    {
        var a = await visits.FindAsync(id, vet);
        if (a is null)
            return NotFound();
        return View(nameof(Details), new VisitDetailsViewModel(a, reject ?? new RejectInput(),
            exam ?? new ExaminationInput { Note = a.ExaminationNote ?? "" }, DateTime.Now));
    }
}
