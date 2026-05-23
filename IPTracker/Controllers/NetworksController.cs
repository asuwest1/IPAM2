using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IPTracker.Data;
using IPTracker.Models;

namespace IPTracker.Controllers;

public class NetworksController : Controller
{
    private readonly ApplicationDbContext _db;

    public NetworksController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var networks = await _db.Networks
            .Include(n => n.IpAddresses)
            .OrderBy(n => n.NetworkAddress)
            .ToListAsync();
        return View(networks);
    }

    public async Task<IActionResult> Details(int id)
    {
        var network = await _db.Networks
            .Include(n => n.IpAddresses)
            .FirstOrDefaultAsync(n => n.Id == id);

        if (network == null) return NotFound();
        return View(network);
    }

    public IActionResult Create()
    {
        return View(new Network());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Network network)
    {
        if (!ModelState.IsValid) return View(network);

        network.SubnetMask ??= CidrToMask(network.CidrPrefix);
        network.CreatedAt = DateTime.UtcNow;
        network.UpdatedAt = DateTime.UtcNow;
        _db.Networks.Add(network);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Network {network.Cidr} added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var network = await _db.Networks.FindAsync(id);
        if (network == null) return NotFound();
        return View(network);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Network network)
    {
        if (id != network.Id) return BadRequest();
        if (!ModelState.IsValid) return View(network);

        network.SubnetMask ??= CidrToMask(network.CidrPrefix);
        network.UpdatedAt = DateTime.UtcNow;
        _db.Update(network);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Network {network.Cidr} updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var network = await _db.Networks.Include(n => n.IpAddresses).FirstOrDefaultAsync(n => n.Id == id);
        if (network == null) return NotFound();
        return View(network);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var network = await _db.Networks.FindAsync(id);
        if (network != null)
        {
            _db.Networks.Remove(network);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Network deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private static string CidrToMask(int cidr)
    {
        uint mask = cidr == 0 ? 0 : ~(uint.MaxValue >> cidr);
        return string.Join(".", new byte[] {
            (byte)(mask >> 24), (byte)(mask >> 16 & 0xFF),
            (byte)(mask >> 8 & 0xFF), (byte)(mask & 0xFF)
        });
    }
}
