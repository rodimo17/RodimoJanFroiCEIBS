using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly InventoryDbContext _context;

    public EquipmentsController(InventoryDbContext context) => _context = context;

    // READ + SEARCH/FILTER (server-side, runs as one SQL query)
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var pattern = $"%{searchString.Trim()}%";
            query = query.Where(e => EF.Functions.Like(e.ItemName, pattern)
                                  || EF.Functions.Like(e.AssetTag, pattern));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.CategoryId == categoryId.Value);
        }

        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        ViewBag.CurrentSearch = searchString;
        ViewBag.IsFiltered = !string.IsNullOrWhiteSpace(searchString) || categoryId.HasValue;

        return View(await query.OrderBy(e => e.ItemName).ToListAsync());
    }

    // CREATE
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View(new Equipment());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Equipment equipment)
    {
        await ValidateEquipmentAsync(equipment);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(equipment.CategoryId);
            return View(equipment);
        }

        _context.Equipments.Add(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was added to the inventory.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    public async Task<IActionResult> Edit(int id)
    {
        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment == null) return NotFound();

        await LoadCategoriesAsync(equipment.CategoryId);
        return View(equipment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Equipment equipment)
    {
        if (id != equipment.Id) return BadRequest();

        await ValidateEquipmentAsync(equipment);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(equipment.CategoryId);
            return View(equipment);
        }

        _context.Equipments.Update(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipment == null) return NotFound();

        if (equipment.BorrowRecords.Any(r => !r.IsReturned))
        {
            ModelState.AddModelError(string.Empty,
                "Cannot delete this equipment because some units are still borrowed. Return them first.");
            return View("Delete", equipment);
        }

        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{equipment.ItemName} ({equipment.AssetTag}) was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Helpers ----------
    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selectedId);
    }

    private async Task ValidateEquipmentAsync(Equipment equipment)
    {
        if (equipment.AvailableStock > equipment.TotalQuantity)
        {
            ModelState.AddModelError(nameof(Equipment.AvailableStock),
                "Available stock cannot be greater than total quantity.");
        }

        bool tagTaken = await _context.Equipments
            .AnyAsync(e => e.AssetTag == equipment.AssetTag && e.Id != equipment.Id);
        if (tagTaken)
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag), "This asset tag is already in use.");
        }
    }
}