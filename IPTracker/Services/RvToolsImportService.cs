using ClosedXML.Excel;
using IPTracker.Data;
using IPTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace IPTracker.Services;

public class RvToolsImportService
{
    private readonly ApplicationDbContext _db;

    public RvToolsImportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ImportHistory> ImportAsync(Stream fileStream, string fileName, string? importedBy = null)
    {
        var history = new ImportHistory
        {
            FileName = fileName,
            ImportedAt = DateTime.UtcNow,
            ImportedBy = importedBy,
            Status = "Processing"
        };
        _db.ImportHistories.Add(history);
        await _db.SaveChangesAsync();

        try
        {
            using var workbook = new XLWorkbook(fileStream);

            var vInfoSheet = FindSheet(workbook, "vInfo");
            if (vInfoSheet == null)
                throw new InvalidOperationException("Could not find 'vInfo' sheet in the RVTools export.");

            var records = ParseVInfoSheet(vInfoSheet);
            history.VmsImported = records.Count;

            var existingIps = await _db.IpAddresses
                .ToDictionaryAsync(ip => ip.Address);

            int newCount = 0, updatedCount = 0;

            foreach (var record in records)
            {
                if (string.IsNullOrWhiteSpace(record.IpAddress)) continue;

                foreach (var rawIp in SplitIps(record.IpAddress))
                {
                    if (!IsValidIp(rawIp)) continue;

                    history.IpsProcessed++;

                    if (existingIps.TryGetValue(rawIp, out var existing))
                    {
                        UpdateFromRvTools(existing, record, history.Id);
                        updatedCount++;
                    }
                    else
                    {
                        var newIp = CreateFromRvTools(rawIp, record, history.Id);
                        _db.IpAddresses.Add(newIp);
                        existingIps[rawIp] = newIp;
                        newCount++;
                    }
                }
            }

            history.NewRecords = newCount;
            history.UpdatedRecords = updatedCount;
            history.Status = "Success";
        }
        catch (Exception ex)
        {
            history.Status = "Failed";
            history.ErrorMessage = ex.Message;
        }

        history.ImportedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return history;
    }

    private IXLWorksheet? FindSheet(XLWorkbook workbook, string name)
    {
        return workbook.Worksheets.FirstOrDefault(ws =>
            ws.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private List<VInfoRecord> ParseVInfoSheet(IXLWorksheet sheet)
    {
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var firstRow = sheet.Row(1);
        foreach (var cell in firstRow.CellsUsed())
            headers[cell.GetString().Trim()] = cell.Address.ColumnNumber;

        var records = new List<VInfoRecord>();
        int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

        for (int r = 2; r <= lastRow; r++)
        {
            var row = sheet.Row(r);
            records.Add(new VInfoRecord
            {
                VmName = GetCell(row, headers, "VM"),
                PowerState = GetCell(row, headers, "Powerstate"),
                Template = GetCell(row, headers, "Template"),
                Config_GuestFullName = GetCell(row, headers, "Config Guest Full Name") ?? GetCell(row, headers, "OS according to VMware"),
                DnsName = GetCell(row, headers, "DNS Name"),
                IpAddress = GetCell(row, headers, "Primary IP Address") ?? GetCell(row, headers, "IP Address"),
                MacAddress = GetCell(row, headers, "Primary MAC Address") ?? GetCell(row, headers, "MAC Address"),
                Cluster = GetCell(row, headers, "Cluster"),
                EsxHost = GetCell(row, headers, "Host"),
                VCenter = GetCell(row, headers, "vCenter"),
                Annotation = GetCell(row, headers, "Annotation"),
                NumCpu = GetCell(row, headers, "CPUs"),
                MemoryMb = GetCell(row, headers, "Memory"),
                Datacenter = GetCell(row, headers, "Datacenter")
            });
        }

        return records.Where(r => !string.IsNullOrWhiteSpace(r.VmName)).ToList();
    }

    private string? GetCell(IXLRow row, Dictionary<string, int> headers, string key)
    {
        if (headers.TryGetValue(key, out int col))
        {
            var val = row.Cell(col).GetString()?.Trim();
            return string.IsNullOrEmpty(val) ? null : val;
        }
        return null;
    }

    private IEnumerable<string> SplitIps(string rawIp)
    {
        return rawIp.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 0);
    }

    private bool IsValidIp(string ip)
    {
        return System.Net.IPAddress.TryParse(ip, out _);
    }

    private IpAddress CreateFromRvTools(string ip, VInfoRecord r, int importId)
    {
        return new IpAddress
        {
            Address = ip,
            Status = IpStatus.Assigned,
            Hostname = r.VmName,
            DnsName = r.DnsName,
            MacAddress = r.MacAddress,
            DeviceType = Models.DeviceType.VirtualMachine,
            AssignedTo = r.VmName,
            OperatingSystem = r.Config_GuestFullName,
            VCenter = r.VCenter,
            EsxHost = r.EsxHost,
            VmName = r.VmName,
            PowerState = r.PowerState,
            Notes = r.Annotation,
            Source = "RVTools",
            ImportHistoryId = importId,
            LastSeen = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    private void UpdateFromRvTools(IpAddress existing, VInfoRecord r, int importId)
    {
        existing.Hostname = r.VmName ?? existing.Hostname;
        existing.DnsName = r.DnsName ?? existing.DnsName;
        existing.MacAddress = r.MacAddress ?? existing.MacAddress;
        existing.DeviceType ??= Models.DeviceType.VirtualMachine;
        existing.AssignedTo = r.VmName ?? existing.AssignedTo;
        existing.OperatingSystem = r.Config_GuestFullName ?? existing.OperatingSystem;
        existing.VCenter = r.VCenter ?? existing.VCenter;
        existing.EsxHost = r.EsxHost ?? existing.EsxHost;
        existing.VmName = r.VmName ?? existing.VmName;
        existing.PowerState = r.PowerState ?? existing.PowerState;
        existing.Status = IpStatus.Assigned;
        existing.Source = "RVTools";
        existing.ImportHistoryId = importId;
        existing.LastSeen = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
    }

    private class VInfoRecord
    {
        public string? VmName { get; set; }
        public string? PowerState { get; set; }
        public string? Template { get; set; }
        public string? Config_GuestFullName { get; set; }
        public string? DnsName { get; set; }
        public string? IpAddress { get; set; }
        public string? MacAddress { get; set; }
        public string? Cluster { get; set; }
        public string? EsxHost { get; set; }
        public string? VCenter { get; set; }
        public string? Annotation { get; set; }
        public string? NumCpu { get; set; }
        public string? MemoryMb { get; set; }
        public string? Datacenter { get; set; }
    }
}
