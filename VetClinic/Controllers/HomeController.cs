using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Models;
using VetClinic.Models.ViewModels;
using VetClinic.Services;

namespace VetClinic.Controllers;

public class HomeController(IServiceManager services, IClinicManager clinic) : Controller
{
    public async Task<IActionResult> Index()
    {
        var active = (await services.GetAllAsync()).Where(s => s.IsActive).ToList();
        return View(new HomeViewModel(active, await clinic.GetSnapshotAsync()));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
