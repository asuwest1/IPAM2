-- Manual schema creation (alternative to EF Core migrations)
-- Run this if you prefer to create tables manually in SQL Server 2019

USE IPTracker;
GO

CREATE TABLE [ImportHistories] (
    [Id]             INT           IDENTITY(1,1) PRIMARY KEY,
    [FileName]       NVARCHAR(255) NOT NULL,
    [ImportedAt]     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    [ImportedBy]     NVARCHAR(100) NULL,
    [VmsImported]    INT           NOT NULL DEFAULT 0,
    [IpsProcessed]   INT           NOT NULL DEFAULT 0,
    [NewRecords]     INT           NOT NULL DEFAULT 0,
    [UpdatedRecords] INT           NOT NULL DEFAULT 0,
    [Status]         NVARCHAR(50)  NOT NULL DEFAULT 'Success',
    [ErrorMessage]   NVARCHAR(1000) NULL,
    [RvToolsVersion] NVARCHAR(50)  NULL
);

CREATE TABLE [Networks] (
    [Id]             INT           IDENTITY(1,1) PRIMARY KEY,
    [NetworkAddress] NVARCHAR(50)  NOT NULL,
    [CidrPrefix]     INT           NOT NULL,
    [SubnetMask]     NVARCHAR(15)  NULL,
    [Gateway]        NVARCHAR(15)  NULL,
    [Description]    NVARCHAR(100) NULL,
    [VlanId]         NVARCHAR(20)  NULL,
    [Location]       NVARCHAR(100) NULL,
    [Site]           NVARCHAR(50)  NULL,
    [IsActive]       BIT           NOT NULL DEFAULT 1,
    [CreatedAt]      DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt]      DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Networks_Address UNIQUE ([NetworkAddress], [CidrPrefix])
);

CREATE TABLE [IpAddresses] (
    [Id]              INT           IDENTITY(1,1) PRIMARY KEY,
    [Address]         NVARCHAR(15)  NOT NULL,
    [NetworkId]       INT           NULL REFERENCES [Networks]([Id]) ON DELETE SET NULL,
    [Status]          INT           NOT NULL DEFAULT 0,  -- 0=Available,1=Assigned,2=Reserved,3=Deprecated
    [Hostname]        NVARCHAR(255) NULL,
    [DnsName]         NVARCHAR(255) NULL,
    [MacAddress]      NVARCHAR(17)  NULL,
    [DeviceType]      INT           NULL,  -- 0=VM,1=PhysicalServer,2=NetworkDevice,3=Storage,4=Workstation,5=Printer,6=Other
    [AssignedTo]      NVARCHAR(200) NULL,
    [OperatingSystem] NVARCHAR(100) NULL,
    [VCenter]         NVARCHAR(100) NULL,
    [EsxHost]         NVARCHAR(100) NULL,
    [VmName]          NVARCHAR(100) NULL,
    [PowerState]      NVARCHAR(50)  NULL,
    [Notes]           NVARCHAR(200) NULL,
    [Owner]           NVARCHAR(100) NULL,
    [Environment]     NVARCHAR(50)  NULL,
    [LastSeen]        DATETIME2     NULL,
    [Source]          NVARCHAR(50)  NULL,  -- 'RVTools' or 'Manual'
    [ImportHistoryId] INT           NULL REFERENCES [ImportHistories]([Id]) ON DELETE SET NULL,
    [CreatedAt]       DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt]       DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_IpAddresses_Address UNIQUE ([Address])
);

CREATE INDEX IX_IpAddresses_NetworkId      ON [IpAddresses]([NetworkId]);
CREATE INDEX IX_IpAddresses_ImportHistoryId ON [IpAddresses]([ImportHistoryId]);
CREATE INDEX IX_IpAddresses_Status         ON [IpAddresses]([Status]);
CREATE INDEX IX_IpAddresses_DeviceType     ON [IpAddresses]([DeviceType]);

-- EF Migrations tracking table (allows coexistence with migrations)
CREATE TABLE [__EFMigrationsHistory] (
    [MigrationId]    NVARCHAR(150) NOT NULL PRIMARY KEY,
    [ProductVersion] NVARCHAR(32)  NOT NULL
);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES ('20260101000000_InitialCreate', '8.0.0');

GO

PRINT 'Schema created successfully.';
GO
