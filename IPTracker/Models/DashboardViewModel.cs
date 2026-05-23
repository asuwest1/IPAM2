namespace IPTracker.Models;

public class DashboardViewModel
{
    public int TotalNetworks { get; set; }
    public int TotalIpAddresses { get; set; }
    public int AssignedIps { get; set; }
    public int AvailableIps { get; set; }
    public int ReservedIps { get; set; }
    public int TotalVMs { get; set; }
    public int TotalPhysicalServers { get; set; }
    public DateTime? LastImport { get; set; }
    public string? LastImportFile { get; set; }
    public List<NetworkUtilization> NetworkUtilizations { get; set; } = new();
    public List<IpAddress> RecentlyAdded { get; set; } = new();
    public List<ImportHistory> RecentImports { get; set; } = new();
    public Dictionary<string, int> IpsByDeviceType { get; set; } = new();
    public Dictionary<string, int> IpsByEnvironment { get; set; } = new();
}

public class NetworkUtilization
{
    public Network Network { get; set; } = null!;
    public int AssignedCount { get; set; }
    public int TotalUsable { get; set; }
    public double UtilizationPercent => TotalUsable > 0 ? (double)AssignedCount / TotalUsable * 100 : 0;
}
