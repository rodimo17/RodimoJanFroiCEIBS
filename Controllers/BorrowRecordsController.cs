using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly InventoryDbContext _context;

    public BorrowRecordsController(InventoryDbContext context) => _context = context;

    // Active borrows first, newest first
    public async Task<IActionResult> Index()
    {
        var records = await _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .OrderBy(r => r.IsReturned)
            .ThenByDescending(r => r.BorrowDate)
            .ToListAsync();
        return View(records);
    }

    // CREATE (borrow)
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View(new BorrowRecord());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BorrowRecord record)
    {
        var equipment = await _context.Equipments.FindAsync(record.EquipmentId);

        // Rule 1: block if under repair or not enough stock
        if (equipment == null)
        {
            ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "Please select an equipment item.");
        }
        else if (!equipment.IsOperational)
        {
            ModelState.AddModelError(string.Empty,
                $"Cannot borrow {equipment.ItemName} ({equipment.AssetTag}) because it is under repair.");
        }
        else if (equipment.AvailableStock < record.Quantity)
        {
            ModelState.AddModelError(string.Empty,
                $"Not enough stock for {equipment.ItemName}. Requested {record.Quantity}, " +
                $"but only {equipment.AvailableStock} unit(s) are available.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(record.BorrowerId, record.EquipmentId);
            return View(record);
        }

        // Rule 2: deduct stock on borrow
        equipment!.AvailableStock -= record.Quantity;
        record.IsReturned = false;

        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();   // saves both the record AND the stock change

        TempData["Success"] = $"Borrowed {record.Quantity} × {equipment.ItemName}. " +
                              $"Remaining stock: {equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    // RETURN (restore stock)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null) return NotFound();

        if (!record.IsReturned && record.Equipment != null)
        {
            record.IsReturned = true;
            record.Equipment.AvailableStock += record.Quantity;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Returned {record.Quantity} × {record.Equipment.ItemName}. " +
                                  $"Stock is now {record.Equipment.AvailableStock}.";
        }

        return RedirectToAction(nameof(Index));
    }

    // DELETE
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Borrower)
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.BorrowRecords
            .Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record != null)
        {
            // If it was never returned, give the units back before deleting
            if (!record.IsReturned && record.Equipment != null)
            {
                record.Equipment.AvailableStock += record.Quantity;
            }

            _context.BorrowRecords.Remove(record);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Borrow record was deleted.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ---------- Helper: dropdowns with helpful labels ----------
    private async Task LoadDropdownsAsync(int? borrowerId = null, int? equipmentId = null)
    {
        var borrowers = await _context.Borrowers.OrderBy(b => b.FullName).ToListAsync();
        ViewBag.Borrowers = new SelectList(
            borrowers.Select(b => new { b.Id, Label = $"{b.FullName} ({b.IdNumber})" }),
            "Id", "Label", borrowerId);

        var equipments = await _context.Equipments.OrderBy(e => e.ItemName).ToListAsync();
        ViewBag.Equipments = new SelectList(
            equipments.Select(e => new
            {
                e.Id,
                Label = $"{e.ItemName} ({e.AssetTag}) - " +
                        (e.IsOperational ? $"{e.AvailableStock} available" : "Under Repair")
            }),
            "Id", "Label", equipmentId);
    }
}