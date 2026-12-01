IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    IF SCHEMA_ID(N'transporters') IS NULL EXEC(N'CREATE SCHEMA [transporters];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE TABLE [transporters].[Transporters] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [ContactPerson] nvarchar(200) NULL,
        [Phone] nvarchar(30) NULL,
        [Email] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Transporters] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE TABLE [transporters].[TransporterClientExceptions] (
        [Id] uniqueidentifier NOT NULL,
        [TransporterId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [OriginPort] nvarchar(200) NOT NULL,
        [Destination] nvarchar(200) NOT NULL,
        [EquipmentType] nvarchar(50) NOT NULL,
        [AgreedPrice] decimal(18,2) NOT NULL,
        [ValidFromUtc] datetime2 NOT NULL,
        [ValidToUtc] datetime2 NOT NULL,
        [Reason] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_TransporterClientExceptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TransporterClientExceptions_Transporters_TransporterId] FOREIGN KEY ([TransporterId]) REFERENCES [transporters].[Transporters] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE TABLE [transporters].[TransporterPortCoverages] (
        [Id] uniqueidentifier NOT NULL,
        [TransporterId] uniqueidentifier NOT NULL,
        [PortName] nvarchar(200) NOT NULL,
        [FreeHours] int NOT NULL,
        [DelayRatePerHour] decimal(18,2) NOT NULL,
        [TahweelaPrice] decimal(18,2) NULL,
        [OfficialReceiptNotes] nvarchar(500) NULL,
        [GeneralNotes] nvarchar(2000) NULL,
        [Status] nvarchar(20) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_TransporterPortCoverages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TransporterPortCoverages_Transporters_TransporterId] FOREIGN KEY ([TransporterId]) REFERENCES [transporters].[Transporters] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE TABLE [transporters].[TransporterLaneRates] (
        [Id] uniqueidentifier NOT NULL,
        [PortCoverageId] uniqueidentifier NOT NULL,
        [Destination] nvarchar(200) NOT NULL,
        [EquipmentType] nvarchar(50) NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_TransporterLaneRates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TransporterLaneRates_TransporterPortCoverages_PortCoverageId] FOREIGN KEY ([PortCoverageId]) REFERENCES [transporters].[TransporterPortCoverages] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE INDEX [IX_TransporterClientExceptions_CustomerId] ON [transporters].[TransporterClientExceptions] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE INDEX [IX_TransporterClientExceptions_TransporterId] ON [transporters].[TransporterClientExceptions] ([TransporterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE INDEX [IX_TransporterLaneRates_PortCoverageId] ON [transporters].[TransporterLaneRates] ([PortCoverageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TransporterPortCoverages_TransporterId_PortName] ON [transporters].[TransporterPortCoverages] ([TransporterId], [PortName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123082319_InitialTransporters'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123082319_InitialTransporters', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    ALTER TABLE [transporters].[TransporterClientExceptions] DROP CONSTRAINT [FK_TransporterClientExceptions_Transporters_TransporterId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[transporters].[TransporterPortCoverages]') AND [c].[name] = N'TahweelaPrice');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [transporters].[TransporterPortCoverages] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [transporters].[TransporterPortCoverages] DROP COLUMN [TahweelaPrice];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[transporters].[TransporterClientExceptions]') AND [c].[name] = N'OriginPort');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [transporters].[TransporterClientExceptions] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [transporters].[TransporterClientExceptions] DROP COLUMN [OriginPort];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    ALTER TABLE [transporters].[TransporterClientExceptions] ADD [PortCoverageId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    CREATE INDEX [IX_TransporterClientExceptions_PortCoverageId] ON [transporters].[TransporterClientExceptions] ([PortCoverageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    ALTER TABLE [transporters].[TransporterClientExceptions] ADD CONSTRAINT [FK_TransporterClientExceptions_TransporterPortCoverages_PortCoverageId] FOREIGN KEY ([PortCoverageId]) REFERENCES [transporters].[TransporterPortCoverages] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    ALTER TABLE [transporters].[TransporterClientExceptions] ADD CONSTRAINT [FK_TransporterClientExceptions_Transporters_TransporterId] FOREIGN KEY ([TransporterId]) REFERENCES [transporters].[Transporters] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123114427_PortScopedClientExceptions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123114427_PortScopedClientExceptions', N'10.0.12');
END;

COMMIT;
GO

