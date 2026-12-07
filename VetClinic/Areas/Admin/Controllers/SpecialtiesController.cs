using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Data;
using VetClinic.Models.Dtos;
using VetClinic.Services;

namespace VetClinic.Areas.Admin.Controllers;

/// <summary>
/// Uzmanlık alanı CRUD işlemleri. Liste ve ekleme formu aynı sayfadadır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class SpecialtiesController(ISpecialtyManager specialties) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.List = await specialties.GetAllAsync();
        return View(new SpecialtyInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyInput input)
    {
        if (ModelState.IsValid)
        {
            var result = await specialties.CreateAsync(input);
            if (result.Succeeded)
            {
                TempData["Success"] = $"\"{input.Name.Trim()}\" uzmanlığı eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(nameof(SpecialtyInput.Name), result.Error!);
        }

        ViewBag.List = await specialties.GetAllAsync();
        return View(nameof(Index), input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await specialties.GetByIdAsync(id);
        if (specialty is null)
            return NotFound();

        ViewBag.Id = id;
        return View(new SpecialtyInput { Name = specialty.Name });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyInput input)
    {
        ViewBag.Id = id;
        if (!ModelState.IsValid)
            return View(input);

        var result = await specialties.UpdateAsync(id, input);
        if (result.NotFound)
            return NotFound();
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(SpecialtyInput.Name), result.Error!);
            return View(input);
        }

        TempData["Success"] = "Uzmanlık güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await specialties.GetByIdAsync(id);
        return specialty is null ? NotFound() : View(specialty);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await specialties.DeleteAsync(id);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Uzmanlık silindi.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
