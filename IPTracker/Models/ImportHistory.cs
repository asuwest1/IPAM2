using System.ComponentModel.DataAnnotations;

namespace IPTracker.Models;

public class ImportHistory
{
    public int Id { get; set; }

    [Required]
    [StringLength(255)]
    [Display(Name = "File Name")]
    public string FileName { get; set; } = string.Empty;

    [Display(Name = "Import Date")]
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;

    [StringLength(100)]
    [Display(Name = "Imported By")]
    public string? ImportedBy { get; set; }

    [Display(Name = "VMs Imported")]
    public int VmsImported { get; set; }

    [Display(Name = "IPs Processed")]
    public int IpsProcessed { get; set; }

    [Display(Name = "New Records")]
    public int NewRecords { get; set; }

    [Display(Name = "Updated Records")]
    public int UpdatedRecords { get; set; }

    [StringLength(50)]
    public string Status { get; set; } = "Success";

    [StringLength(1000)]
    public string? ErrorMessage { get; set; }

    [StringLength(50)]
    [Display(Name = "RVTools Version")]
    public string? RvToolsVersion { get; set; }

    public ICollection<IpAddress> IpAddresses { get; set; } = new List<IpAddress>();
}
