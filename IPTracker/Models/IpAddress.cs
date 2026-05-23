using System.ComponentModel.DataAnnotations;

namespace IPTracker.Models;

public enum IpStatus
{
    Available,
    Assigned,
    Reserved,
    Deprecated
}

public enum DeviceType
{
    VirtualMachine,
    PhysicalServer,
    NetworkDevice,
    StorageDevice,
    Workstation,
    Printer,
    Other
}

public class IpAddress
{
    public int Id { get; set; }

    [Required]
    [StringLength(15)]
    [Display(Name = "IP Address")]
    public string Address { get; set; } = string.Empty;

    public int? NetworkId { get; set; }
    public Network? Network { get; set; }

    [Display(Name = "Status")]
    public IpStatus Status { get; set; } = IpStatus.Available;

    [StringLength(255)]
    [Display(Name = "Hostname")]
    public string? Hostname { get; set; }

    [StringLength(255)]
    [Display(Name = "DNS Name")]
    public string? DnsName { get; set; }

    [StringLength(17)]
    [Display(Name = "MAC Address")]
    public string? MacAddress { get; set; }

    [Display(Name = "Device Type")]
    public DeviceType? DeviceType { get; set; }

    [StringLength(200)]
    [Display(Name = "Assigned To")]
    public string? AssignedTo { get; set; }

    [StringLength(100)]
    [Display(Name = "Operating System")]
    public string? OperatingSystem { get; set; }

    [StringLength(100)]
    [Display(Name = "vCenter / Cluster")]
    public string? VCenter { get; set; }

    [StringLength(100)]
    [Display(Name = "ESX Host")]
    public string? EsxHost { get; set; }

    [StringLength(100)]
    [Display(Name = "VM Name")]
    public string? VmName { get; set; }

    [StringLength(50)]
    [Display(Name = "Power State")]
    public string? PowerState { get; set; }

    [StringLength(200)]
    public string? Notes { get; set; }

    [StringLength(100)]
    [Display(Name = "Owner / Team")]
    public string? Owner { get; set; }

    [StringLength(50)]
    public string? Environment { get; set; }

    [Display(Name = "Last Seen")]
    public DateTime? LastSeen { get; set; }

    [Display(Name = "Source")]
    [StringLength(50)]
    public string? Source { get; set; } // "RVTools", "Manual"

    public int? ImportHistoryId { get; set; }
    public ImportHistory? ImportHistory { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
