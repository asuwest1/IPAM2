using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using IPTracker.Data;
using IPTracker.Models;

namespace IPTracker.Controllers;

public class IpAddressesController : Controller
{
    private readonly ApplicationDbContext _db;

    public IpAddressesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(
        string? search,
        int? networkId,
        IpStatus? status,
        DeviceType? deviceType,
        string? environment,
        int page = 1)
    {
        const int pageSize = 50;
        var query = _db.IpAddresses.Include(ip => ip.Network).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(ip =>
                ip.Address.Contains(search) ||
                (ip.Hostname != null && ip.Hostname.Contains(search)) ||
                (ip.DnsName != null && ip.DnsName.Contains(search)) ||
                (ip.AssignedTo != null && ip.AssignedTo.Contains(search)) ||
                (ip.VmName != null && ip.VmName.Contains(search)) ||
                (ip.MacAddress != null && ip.MacAddress.Contains(search)));
        }

        if (networkId.HasValue)
            query = query.Where(ip => ip.NetworkId == networkId);

        if (status.HasValue)
            query = query.Where(ip => ip.Status == status);

        if (deviceType.HasValue)
            query = query.Where(ip => ip.DeviceType == deviceType);

        if (!string.IsNullOrWhiteSpace(environment))
            query = query.Where(ip => ip.Environment == environment);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(ip => EF.Functions.Like(ip.Address, "%.%")
                ? ip.Address
                : ip.Address)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.NetworkId = networkId;
        ViewBag.Status = status;
        ViewBag.DeviceType = deviceType;
        ViewBag.Environment = environment;
        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
        ViewBag.TotalCount = total;
        ViewBag.Networks = new SelectList(await _db.Networks.OrderBy(n => n.NetworkAddress).ToListAsync(), "Id", "Cidr");
        ViewBag.Environments = await _db.IpAddresses.Where(ip => ip.Environment != null)
            .Select(ip => ip.Environment!).Distinct().OrderBy(e => e).ToListAsync();

        return View(items);
    }

    public async Task<IActionResult> Details(int id)
    {
        var ip = await _db.IpAddresses
            .Include(i => i.Network)
            .Include(i => i.ImportHistory)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (ip == null) return NotFound();
        return View(ip);
    }

    public async Task<IActionResult> Create()
    {
        await LoadNetworksSelectList();
        return View(new IpAddress { Status = IpStatus.Assigned, Source = "Manual" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IpAddress ip)
    {
        if (!System.Net.IPAddress.TryParse(ip.Address, out _))
            ModelState.AddModelError("Address", "Invalid IP address format.");

        if (!ModelState.IsValid)
        {
            await LoadNetworksSelectList();
            return View(ip);
        }

        if (await _db.IpAddresses.AnyAsync(i => i.Address == ip.Address))
        {
            ModelState.AddModelError("Address", "This IP address already exists.");
            await LoadNetworksSelectList();
            return View(ip);
        }

        ip.Source = "Manual";
        ip.CreatedAt = DateTime.UtcNow;
        ip.UpdatedAt = DateTime.UtcNow;
        _db.IpAddresses.Add(ip);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"IP address {ip.Address} added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ip = await _db.IpAddresses.FindAsync(id);
        if (ip == null) return NotFound();
        await LoadNetworksSelectList();
        return View(ip);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IpAddress ip)
    {
        if (id != ip.Id) return BadRequest();

        if (!System.Net.IPAddress.TryParse(ip.Address, out _))
            ModelState.AddModelError("Address", "Invalid IP address format.");

        if (!ModelState.IsValid)
        {
            await LoadNetworksSelectList();
            return View(ip);
        }

        if (await _db.IpAddresses.AnyAsync(i => i.Address == ip.Address && i.Id != id))
        {
            ModelState.AddModelError("Address", "This IP address already exists.");
            await LoadNetworksSelectList();
            return View(ip);
        }

        ip.UpdatedAt = DateTime.UtcNow;
        _db.Update(ip);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"IP address {ip.Address} updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var ip = await _db.IpAddresses.Include(i => i.Network).FirstOrDefaultAsync(i => i.Id == id);
        if (ip == null) return NotFound();
        return View(ip);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ip = await _db.IpAddresses.FindAsync(id);
        if (ip != null)
        {
            _db.IpAddresses.Remove(ip);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"IP address deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadNetworksSelectList()
    {
        ViewBag.Networks = new SelectList(
            await _db.Networks.OrderBy(n => n.NetworkAddress).ToListAsync(),
            "Id", "Cidr");
    }
}
