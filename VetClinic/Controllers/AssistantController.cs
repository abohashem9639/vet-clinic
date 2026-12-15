using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VetClinic.Data;

namespace VetClinic.Controllers;

[Authorize(Roles = Roles.Member)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AssistantController(IOptionsMonitor<BearerTokenOptions> options) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Connect()
    {
        var ticket = new AuthenticationTicket(User, new AuthenticationProperties
        {
            ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
        }, "ClinicMcp");
        ViewData["Token"] = options.Get("ClinicMcp").BearerTokenProtector.Protect(ticket);
        return View("Index");
    }
}
