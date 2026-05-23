# IP Address Tracker — Deployment Guide
## Windows Server 2019 + SQL Server 2019 + IIS

---

## Prerequisites

- Windows Server 2019
- SQL Server 2019 (any edition)
- IIS with ASP.NET Core Module v2 (ANCM)
- .NET 8 Hosting Bundle (for IIS)

---

## Step 1: Install .NET 8 Hosting Bundle on Windows Server

1. Download from: https://dotnet.microsoft.com/download/dotnet/8.0
   - Select **"Hosting Bundle"** (not SDK)
2. Run the installer on the Windows Server 2019 host
3. Restart IIS after install: `iisreset`

---

## Step 2: Publish the Application

From a developer machine with .NET 8 SDK:

```powershell
cd IPTracker
dotnet publish -c Release -o C:\publish\IPTracker
```

Or to publish as a self-contained app (no .NET required on server):
```powershell
dotnet publish -c Release -r win-x64 --self-contained -o C:\publish\IPTracker
```

Copy the contents of `C:\publish\IPTracker` to the server.

---

## Step 3: Create the Database

1. Open SQL Server Management Studio (SSMS) on the SQL Server 2019 host
2. Run `sql/create-database.sql` to create the `IPTracker` database
3. The application will automatically apply EF Core migrations on first startup

**Connection string options:**

Windows Authentication (recommended):
```
Server=YOUR_SERVER\INSTANCE;Database=IPTracker;Integrated Security=True;TrustServerCertificate=True;
```

SQL Authentication:
```
Server=YOUR_SERVER;Database=IPTracker;User Id=iptracker_app;Password=YourPassword;TrustServerCertificate=True;
```

Update `appsettings.Production.json` with the correct connection string.

---

## Step 4: Configure IIS

### Create Application Pool

```powershell
# Run in PowerShell as Administrator
Import-Module WebAdministration

New-WebAppPool -Name "IPTracker"
Set-ItemProperty IIS:\AppPools\IPTracker -name processModel.identityType -value 2  # LocalSystem
Set-ItemProperty IIS:\AppPools\IPTracker -name managedRuntimeVersion -value ""     # No managed runtime
```

Or via IIS Manager:
1. Open **IIS Manager**
2. Right-click **Application Pools** → **Add Application Pool**
3. Name: `IPTracker`
4. .NET CLR Version: **No Managed Code**
5. Managed pipeline mode: **Integrated**

### Create Website / Application

```powershell
New-Website -Name "IPTracker" `
    -Port 80 `
    -PhysicalPath "C:\inetpub\wwwroot\IPTracker" `
    -ApplicationPool "IPTracker"
```

Or via IIS Manager:
1. Copy published files to `C:\inetpub\wwwroot\IPTracker`
2. Right-click **Sites** → **Add Website**
3. Site name: `IPTracker`
4. Application pool: `IPTracker`
5. Physical path: path to published files
6. Binding: HTTP port 80 (or HTTPS 443 with certificate)

### Configure HTTPS (recommended)

1. In IIS Manager, select the site → **Bindings** → **Add**
2. Type: HTTPS, Port: 443
3. Select your SSL certificate
4. Update `web.config` to enable HTTPS redirection

---

## Step 5: File Upload Permissions

The application pool identity needs write access for temp files during Excel upload:

```powershell
# Grant IIS AppPool identity read/write to the app directory
$appPath = "C:\inetpub\wwwroot\IPTracker"
icacls $appPath /grant "IIS AppPool\IPTracker:(OI)(CI)M"
```

---

## Step 6: Configure Connection String

Edit `appsettings.Production.json` on the server:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=SQLSERVER;Database=IPTracker;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

Or set as an environment variable in IIS (more secure):
- IIS Manager → Site → Configuration Editor
- `system.webServer/aspNetCore/environmentVariables`
- Add: `ConnectionStrings__DefaultConnection` = your connection string

---

## Step 7: Grant SQL Permissions (Windows Auth)

If using Windows Authentication, the IIS App Pool identity needs SQL access:

```sql
-- In SQL Server Management Studio
USE IPTracker;
CREATE LOGIN [IIS APPPOOL\IPTracker] FROM WINDOWS;
CREATE USER [IIS APPPOOL\IPTracker] FOR LOGIN [IIS APPPOOL\IPTracker];
ALTER ROLE db_datareader ADD MEMBER [IIS APPPOOL\IPTracker];
ALTER ROLE db_datawriter ADD MEMBER [IIS APPPOOL\IPTracker];
ALTER ROLE db_ddladmin   ADD MEMBER [IIS APPPOOL\IPTracker];  -- For migrations
```

---

## Step 8: Test the Application

1. Open a browser and navigate to `http://YOUR_SERVER/`
2. The application will auto-create database tables on first run
3. Start by adding networks under **Networks → Add Network**
4. Upload your first RVTools export under **RVTools Import**

---

## Application Architecture

```
IPTracker/
├── Controllers/
│   ├── HomeController.cs         # Dashboard
│   ├── IpAddressesController.cs  # IP CRUD + search/filter
│   ├── NetworksController.cs     # Network CRUD
│   └── ImportController.cs       # RVTools Excel import
├── Models/
│   ├── IpAddress.cs              # IP address entity
│   ├── Network.cs                # Network/subnet entity
│   ├── ImportHistory.cs          # Import log entity
│   └── DashboardViewModel.cs     # Dashboard stats
├── Services/
│   └── RvToolsImportService.cs   # Excel parsing (ClosedXML)
├── Data/
│   └── ApplicationDbContext.cs   # EF Core DbContext
├── Migrations/                   # EF Core schema migrations
├── Views/                        # Razor views (Bootstrap 5)
├── sql/
│   ├── create-database.sql       # DB creation script
│   └── manual-schema.sql         # Manual table creation
├── web.config                    # IIS hosting config
├── appsettings.json              # Default config
└── appsettings.Production.json   # Production config (edit this)
```

---

## RVTools Import Notes

The import reads the **vInfo** sheet from the RVTools Excel export.

**Columns read:**
- `VM` → VM Name / Hostname
- `Powerstate` → Power state
- `Primary IP Address` or `IP Address` → IP address (supports comma-separated)
- `DNS Name` → DNS name
- `Primary MAC Address` → MAC address
- `Config Guest Full Name` / `OS according to VMware` → Operating system
- `vCenter` → vCenter server
- `Host` → ESX host
- `Cluster` → Cluster name
- `Annotation` → Notes

**Import behavior:**
- New IPs are added as `Assigned` / `VirtualMachine` type
- Existing IPs (matched by address) are updated with latest RVTools data
- Manual entries are never deleted by import

---

## Troubleshooting

| Issue | Resolution |
|-------|-----------|
| 502.5 Bad Gateway | .NET 8 Hosting Bundle not installed; run `iisreset` after install |
| DB connection failed | Check connection string in `appsettings.Production.json` |
| Import fails | Ensure Excel file has a `vInfo` sheet; check ErrorMessage in import log |
| File upload too large | Increase `maxAllowedContentLength` in `web.config` |
| Access denied to DB | Grant `db_datareader`/`db_datawriter`/`db_ddladmin` to the app pool identity |
