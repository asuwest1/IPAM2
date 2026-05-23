using System.ComponentModel.DataAnnotations;

namespace IPTracker.Models;

public class Network
{
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    [Display(Name = "Network Address")]
    public string NetworkAddress { get; set; } = string.Empty;

    [Required]
    [Range(0, 32)]
    [Display(Name = "CIDR Prefix")]
    public int CidrPrefix { get; set; }

    [StringLength(15)]
    [Display(Name = "Subnet Mask")]
    public string? SubnetMask { get; set; }

    [StringLength(15)]
    public string? Gateway { get; set; }

    [StringLength(100)]
    public string? Description { get; set; }

    [StringLength(20)]
    [Display(Name = "VLAN ID")]
    public string? VlanId { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(50)]
    public string? Site { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<IpAddress> IpAddresses { get; set; } = new List<IpAddress>();

    [Display(Name = "Network CIDR")]
    public string Cidr => $"{NetworkAddress}/{CidrPrefix}";

    [Display(Name = "Total IPs")]
    public int TotalIps => CidrPrefix >= 31 ? (int)Math.Pow(2, 32 - CidrPrefix)
                                             : (int)Math.Pow(2, 32 - CidrPrefix) - 2;
}
