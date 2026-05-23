using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IPTracker.Data;
using IPTracker.Models;

namespace IPTracker.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var ipAddresses = await _db.IpAddresses.Include(ip => ip.Network).ToListAsync();
        var networks = await _db.Networks.Include(n => n.IpAddresses).ToListAsync();
        var recentImports = await _db.ImportHistories.OrderByDescending(i => i.ImportedAt).Take(5).ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalNetworks = networks.Count,
            TotalIpAddresses = ipAddresses.Count,
            AssignedIps = ipAddresses.Count(ip => ip.Status == IpStatus.Assigned),
            AvailableIps = ipAddresses.Count(ip => ip.Status == IpStatus.Available),
            ReservedIps = ipAddresses.Count(ip => ip.Status == IpStatus.Reserved),
            TotalVMs = ipAddresses.Count(ip => ip.DeviceType == DeviceType.VirtualMachine),
            TotalPhysicalServers = ipAddresses.Count(ip => ip.DeviceType == DeviceType.PhysicalServer),
            LastImport = recentImports.FirstOrDefault()?.ImportedAt,
            LastImportFile = recentImports.FirstOrDefault()?.FileName,
            RecentlyAdded = ipAddresses.OrderByDescending(ip => ip.CreatedAt).Take(10).ToList(),
            RecentImports = recentImports,
            NetworkUtilizations = networks.Select(n => new NetworkUtilization
            {
                Network = n,
                AssignedCount = n.IpAddresses.Count(ip => ip.Status == IpStatus.Assigned),
                TotalUsable = n.TotalIps
            }).OrderByDescending(u => u.AssignedCount).Take(10).ToList(),
            IpsByDeviceType = ipAddresses
                .Where(ip => ip.DeviceType.HasValue)
                .GroupBy(ip => ip.DeviceType!.Value.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            IpsByEnvironment = ipAddresses
                .Where(ip => !string.IsNullOrEmpty(ip.Environment))
                .GroupBy(ip => ip.Environment!)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return View(vm);
    }
}
