using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IPTracker.Data;
using IPTracker.Services;

namespace IPTracker.Controllers;

public class ImportController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RvToolsImportService _importService;

    public ImportController(ApplicationDbContext db, RvToolsImportService importService)
    {
        _db = db;
        _importService = importService;
    }

    public async Task<IActionResult> Index()
    {
        var history = await _db.ImportHistories
            .OrderByDescending(i => i.ImportedAt)
            .ToListAsync();
        return View(history);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload.";
            return RedirectToAction(nameof(Index));
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
        {
            TempData["Error"] = "Only Excel files (.xlsx, .xls) are supported.";
            return RedirectToAction(nameof(Index));
        }

        if (file.Length > 50 * 1024 * 1024)
        {
            TempData["Error"] = "File size exceeds 50MB limit.";
            return RedirectToAction(nameof(Index));
        }

        using var stream = file.OpenReadStream();
        var result = await _importService.ImportAsync(stream, file.FileName);

        if (result.Status == "Success")
            TempData["Success"] = $"Import complete: {result.NewRecords} new, {result.UpdatedRecords} updated, {result.IpsProcessed} IPs processed from {result.VmsImported} VMs.";
        else
            TempData["Error"] = $"Import failed: {result.ErrorMessage}";

        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var history = await _db.ImportHistories
            .Include(ih => ih.IpAddresses)
            .ThenInclude(ip => ip.Network)
            .FirstOrDefaultAsync(ih => ih.Id == id);

        if (history == null) return NotFound();
        return View(history);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var history = await _db.ImportHistories.FindAsync(id);
        if (history != null)
        {
            _db.ImportHistories.Remove(history);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Import record deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
