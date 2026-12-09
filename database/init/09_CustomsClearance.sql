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
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    IF SCHEMA_ID(N'customs') IS NULL EXEC(N'CREATE SCHEMA [customs];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[CustomsShipments] (
        [Id] uniqueidentifier NOT NULL,
        [ReportType] nvarchar(20) NOT NULL,
        [ShipmentNumber] nvarchar(120) NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [CertificateNumber] nvarchar(120) NULL,
        [Status] nvarchar(20) NOT NULL,
        [LatestUpdate] nvarchar(max) NULL,
        [ClosedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CustomsShipments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsShipments_ReportType] CHECK ([ReportType] IN ('OceanImport', 'OceanExport', 'Domestic')),
        CONSTRAINT [CK_CustomsShipments_Status] CHECK ([Status] IN ('Open', 'Closed'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[CustomsContainers] (
        [Id] uniqueidentifier NOT NULL,
        [ShipmentId] uniqueidentifier NOT NULL,
        [Ordinal] smallint NOT NULL,
        [ContainerType] nvarchar(10) NOT NULL,
        CONSTRAINT [PK_CustomsContainers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsContainers_ContainerType] CHECK ([ContainerType] IN ('20', '40', '40 HC', '45 HC')),
        CONSTRAINT [CK_CustomsContainers_Ordinal] CHECK ([Ordinal] >= 1),
        CONSTRAINT [FK_CustomsContainers_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[CustomsUpdateLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ShipmentId] uniqueidentifier NOT NULL,
        [UpdateText] nvarchar(max) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_CustomsUpdateLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomsUpdateLogs_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[DomesticImportDetails] (
        [ShipmentId] uniqueidentifier NOT NULL,
        [CommercialInvoiceNumber] nvarchar(120) NOT NULL,
        [NumberOfPieces] int NOT NULL,
        [MissingDocs] nvarchar(2000) NULL,
        [DateOfReceivingMissingDocs] date NULL,
        CONSTRAINT [PK_DomesticImportDetails] PRIMARY KEY ([ShipmentId]),
        CONSTRAINT [CK_DomesticImportDetails_NumberOfPieces] CHECK ([NumberOfPieces] >= 1),
        CONSTRAINT [FK_DomesticImportDetails_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[OceanExportDetails] (
        [ShipmentId] uniqueidentifier NOT NULL,
        [ClearanceType] nvarchar(20) NOT NULL,
        [CustomsArea] nvarchar(200) NULL,
        [NumberOfContainers] int NOT NULL,
        [ContainerType] nvarchar(10) NULL,
        [Pol] nvarchar(200) NULL,
        [Pod] nvarchar(200) NULL,
        [BookingNumber] nvarchar(120) NOT NULL,
        [CommercialInvoiceNumber] nvarchar(120) NOT NULL,
        [Cutoff] datetime2 NULL,
        [LoadingDate] date NULL,
        [CertificateDate] date NULL,
        [DateOfCoo] date NULL,
        [DateOfReceivingForm13] date NULL,
        CONSTRAINT [PK_OceanExportDetails] PRIMARY KEY ([ShipmentId]),
        CONSTRAINT [CK_OceanExportDetails_ClearanceType] CHECK ([ClearanceType] IN ('Certificate', 'Bosla')),
        CONSTRAINT [CK_OceanExportDetails_ContainerType] CHECK ([ContainerType] IS NULL OR [ContainerType] IN ('20', '40', '40 HC', '45 HC')),
        CONSTRAINT [CK_OceanExportDetails_CustomsArea] CHECK ([ClearanceType] = 'Bosla' OR ([ClearanceType] = 'Certificate' AND ([CustomsArea] IS NULL OR [CustomsArea] = ''))),
        CONSTRAINT [CK_OceanExportDetails_NumberOfContainers] CHECK ([NumberOfContainers] BETWEEN 1 AND 10000),
        CONSTRAINT [FK_OceanExportDetails_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE TABLE [customs].[OceanImportDetails] (
        [ShipmentId] uniqueidentifier NOT NULL,
        [ClearanceType] nvarchar(20) NOT NULL,
        [AcidNumber] nvarchar(19) NULL,
        [Mbl] nvarchar(120) NOT NULL,
        [Hbl] nvarchar(120) NULL,
        [CustomsDeclarations] nvarchar(500) NULL,
        [NumberOfContainers] int NULL,
        [ContainerType] nvarchar(10) NULL,
        [ShippingLine] nvarchar(200) NULL,
        [Commodity] nvarchar(500) NULL,
        [Pod] nvarchar(200) NULL,
        [Terminal] nvarchar(200) NULL,
        [EtaDate] date NOT NULL,
        [AtaDate] date NULL,
        [FreeTime] int NULL,
        [DateOfFreeTimeEnd] date NULL,
        [DoDate] date NULL,
        [MissingDocs] nvarchar(2000) NULL,
        [InspectionDate] date NULL,
        [CurrentStage] nvarchar(200) NULL,
        CONSTRAINT [PK_OceanImportDetails] PRIMARY KEY ([ShipmentId]),
        CONSTRAINT [CK_OceanImportDetails_AcidNumber] CHECK ([AcidNumber] IS NULL OR (LEN([AcidNumber]) = 19 AND [AcidNumber] NOT LIKE '%[^0-9]%')),
        CONSTRAINT [CK_OceanImportDetails_ClearanceType] CHECK ([ClearanceType] IN ('Import', 'Transit')),
        CONSTRAINT [CK_OceanImportDetails_ContainerType] CHECK ([ContainerType] IS NULL OR [ContainerType] IN ('20', '40', '40 HC', '45 HC')),
        CONSTRAINT [CK_OceanImportDetails_FreeTime] CHECK ([FreeTime] IS NULL OR [FreeTime] >= 0),
        CONSTRAINT [CK_OceanImportDetails_NumberOfContainers] CHECK ([NumberOfContainers] IS NULL OR [NumberOfContainers] BETWEEN 1 AND 10000),
        CONSTRAINT [FK_OceanImportDetails_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomsContainers_ShipmentId_Ordinal] ON [customs].[CustomsContainers] ([ShipmentId], [Ordinal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE INDEX [IX_CustomsShipments_ClientId] ON [customs].[CustomsShipments] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE INDEX [IX_CustomsShipments_ReportType_Status] ON [customs].[CustomsShipments] ([ReportType], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomsShipments_ReportType_CertificateNumber] ON [customs].[CustomsShipments] ([ReportType], [CertificateNumber]) WHERE [CertificateNumber] IS NOT NULL AND [CertificateNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomsShipments_ReportType_ShipmentNumber] ON [customs].[CustomsShipments] ([ReportType], [ShipmentNumber]) WHERE [ShipmentNumber] IS NOT NULL AND [ShipmentNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    CREATE INDEX [IX_CustomsUpdateLogs_ShipmentId_UpdatedAtUtc] ON [customs].[CustomsUpdateLogs] ([ShipmentId], [UpdatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_DomesticImportDetails_CommercialInvoiceNumber] ON [customs].[DomesticImportDetails] ([CommercialInvoiceNumber]) WHERE [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanExportDetails_BookingNumber] ON [customs].[OceanExportDetails] ([BookingNumber]) WHERE [BookingNumber] IS NOT NULL AND [BookingNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanExportDetails_CommercialInvoiceNumber] ON [customs].[OceanExportDetails] ([CommercialInvoiceNumber]) WHERE [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_AcidNumber] ON [customs].[OceanImportDetails] ([AcidNumber]) WHERE [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_Hbl] ON [customs].[OceanImportDetails] ([Hbl]) WHERE [Hbl] IS NOT NULL AND [Hbl] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_Mbl] ON [customs].[OceanImportDetails] ([Mbl]) WHERE [Mbl] IS NOT NULL AND [Mbl] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124115143_InitialCustomsClearance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124115143_InitialCustomsClearance', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT [CK_OceanImportDetails_ContainerType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT [CK_OceanExportDetails_ContainerType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    ALTER TABLE [customs].[CustomsContainers] DROP CONSTRAINT [CK_CustomsContainers_ContainerType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'ContainerType');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [customs].[OceanImportDetails] ALTER COLUMN [ContainerType] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanExportDetails]') AND [c].[name] = N'ContainerType');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [customs].[OceanExportDetails] ALTER COLUMN [ContainerType] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsContainers]') AND [c].[name] = N'ContainerType');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsContainers] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [customs].[CustomsContainers] ALTER COLUMN [ContainerType] nvarchar(30) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_ContainerType] CHECK ([ContainerType] IS NULL OR [ContainerType] IN (''DryStandard20'', ''DryStandard40'', ''DryHigh40'', ''DryHigh45'', ''ReeferStandard20'', ''ReeferHigh40'', ''OpenTop20'', ''OpenTop40'', ''OpenTopHigh40'', ''FlatStandard40'', ''FlatHigh40'', ''Flat20'', ''Tank20'', ''Tank40'', ''20'', ''40'', ''40 HC'', ''45 HC''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanExportDetails] ADD CONSTRAINT [CK_OceanExportDetails_ContainerType] CHECK ([ContainerType] IS NULL OR [ContainerType] IN (''DryStandard20'', ''DryStandard40'', ''DryHigh40'', ''DryHigh45'', ''ReeferStandard20'', ''ReeferHigh40'', ''OpenTop20'', ''OpenTop40'', ''OpenTopHigh40'', ''FlatStandard40'', ''FlatHigh40'', ''Flat20'', ''Tank20'', ''Tank40'', ''20'', ''40'', ''40 HC'', ''45 HC''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsContainers] ADD CONSTRAINT [CK_CustomsContainers_ContainerType] CHECK ([ContainerType] IN (''DryStandard20'', ''DryStandard40'', ''DryHigh40'', ''DryHigh45'', ''ReeferStandard20'', ''ReeferHigh40'', ''OpenTop20'', ''OpenTop40'', ''OpenTopHigh40'', ''FlatStandard40'', ''FlatHigh40'', ''Flat20'', ''Tank20'', ''Tank40'', ''20'', ''40'', ''40 HC'', ''45 HC''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125082958_ExpandCustomsContainerTypes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125082958_ExpandCustomsContainerTypes', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    DROP INDEX [IX_CustomsShipments_ReportType_Status] ON [customs].[CustomsShipments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    DROP INDEX [UX_CustomsShipments_ReportType_CertificateNumber] ON [customs].[CustomsShipments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    DROP INDEX [UX_CustomsShipments_ReportType_ShipmentNumber] ON [customs].[CustomsShipments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [DeletedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [DeletedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [DeletedByUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_CustomsShipments_Inactive_ReportType_DeletedAtUtc] ON [customs].[CustomsShipments] ([IsDeleted], [ReportType], [DeletedAtUtc] DESC) WHERE [IsDeleted] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    CREATE INDEX [IX_CustomsShipments_IsDeleted_ReportType_Status] ON [customs].[CustomsShipments] ([IsDeleted], [ReportType], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomsShipments_ReportType_CertificateNumber] ON [customs].[CustomsShipments] ([ReportType], [CertificateNumber]) WHERE [IsDeleted] = 0 AND [CertificateNumber] IS NOT NULL AND [CertificateNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomsShipments_ReportType_ShipmentNumber] ON [customs].[CustomsShipments] ([ReportType], [ShipmentNumber]) WHERE [IsDeleted] = 0 AND [ShipmentNumber] IS NOT NULL AND [ShipmentNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126122703_AddCustomsShipmentSoftDelete'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126122703_AddCustomsShipmentSoftDelete', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126140419_AddOceanImportTrack'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [Track] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126140419_AddOceanImportTrack'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_Track] CHECK ([Track] IS NULL OR [Track] IN (''Blue'', ''Yellow'', ''Green'', ''Red'', ''GreenImports''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126140419_AddOceanImportTrack'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126140419_AddOceanImportTrack', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126153435_AddCustomsFinanceRequests'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceRequests] (
        [ShipmentId] uniqueidentifier NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [DeferredUntilDate] date NULL,
        [Note] nvarchar(500) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovedByName] nvarchar(200) NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedByName] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_CustomsFinanceRequests] PRIMARY KEY ([ShipmentId]),
        CONSTRAINT [CK_CustomsFinanceRequests_DeferredUntilDate] CHECK ([Status] <> 'Deferred' OR [DeferredUntilDate] IS NOT NULL),
        CONSTRAINT [CK_CustomsFinanceRequests_Status] CHECK ([Status] IN ('Pending', 'Approved', 'Deferred', 'OnHold')),
        CONSTRAINT [FK_CustomsFinanceRequests_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126153435_AddCustomsFinanceRequests'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceRequests_Status_DeferredUntilDate] ON [customs].[CustomsFinanceRequests] ([Status], [DeferredUntilDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261126153435_AddCustomsFinanceRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261126153435_AddCustomsFinanceRequests', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [Egp] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [Eur] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [Usd] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Egp] CHECK ([Egp] IS NULL OR [Egp] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Eur] CHECK ([Eur] IS NULL OR [Eur] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Usd] CHECK ([Usd] IS NULL OR [Usd] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129073515_AddCustomsFinanceAmounts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129073515_AddCustomsFinanceAmounts', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129080251_AddCustomsFinanceDraftStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129080251_AddCustomsFinanceDraftStatus'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Status] CHECK ([Status] IN (''Pending'', ''Approved'', ''Deferred'', ''OnHold'', ''Draft''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129080251_AddCustomsFinanceDraftStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129080251_AddCustomsFinanceDraftStatus', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129100804_AddCustomsShipmentSoftLockFields'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [LockedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129100804_AddCustomsShipmentSoftLockFields'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [LockedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129100804_AddCustomsShipmentSoftLockFields'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [LockedByUserId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129100804_AddCustomsShipmentSoftLockFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129100804_AddCustomsShipmentSoftLockFields', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [ClosedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [ClosedByUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostReceivedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostReceivedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostReceivedByUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostSentAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostSentByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CostSentByUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130083951_AddCustomsCloseAuditAndCostStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130083951_AddCustomsCloseAuditAndCostStatus', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [FclDecidedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [FclDecidedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [FclOperationId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [FclSuggestedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [FclSuggestionStatus] nvarchar(20) NOT NULL DEFAULT N'None';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    CREATE INDEX [IX_OceanImportDetails_FclSuggestionStatus] ON [customs].[OceanImportDetails] ([FclSuggestionStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_FclSuggestionStatus] CHECK ([FclSuggestionStatus] IN (''None'', ''Pending'', ''Approved'', ''Dismissed''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    -- Wrapped in EXEC: FclSuggestionStatus/FclSuggestedAtUtc are added earlier in this same batch,
    -- so a static UPDATE fails batch compilation on a database that does not have them yet.
    EXEC(N'
    UPDATE d
    SET d.[FclSuggestionStatus] = N''Pending'',
        d.[FclSuggestedAtUtc] = SYSUTCDATETIME()
    FROM [customs].[OceanImportDetails] AS d
    INNER JOIN [customs].[CustomsShipments] AS s ON s.[Id] = d.[ShipmentId]
    WHERE s.[ReportType] = N''OceanImport''
      AND s.[Status] = N''Open''
      AND s.[IsDeleted] = 0
      AND d.[FclSuggestionStatus] = N''None''
      AND LTRIM(RTRIM(d.[CurrentStage])) = N''Inspection has been completed, and we are waiting for the inspection report to be Approved'';
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130090806_AddOceanImportFclSuggestion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130090806_AddOceanImportFclSuggestion', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [PK_CustomsFinanceRequests];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    DROP INDEX [IX_CustomsFinanceRequests_Status_DeferredUntilDate] ON [customs].[CustomsFinanceRequests];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [Id] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [ItemName] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [Kind] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    -- Wrapped in EXEC: columns are added earlier in this same batch (see note above).
    EXEC(N'
    UPDATE [customs].[CustomsFinanceRequests]
    SET [Id] = NEWID()
    WHERE [Id] IS NULL;

    UPDATE [customs].[CustomsFinanceRequests]
    SET [Kind] = N''Arrival''
    WHERE [Kind] IS NULL OR [Kind] = N'''';

    UPDATE [customs].[CustomsFinanceRequests]
    SET [ItemName] = N''DTHC''
    WHERE [ItemName] IS NULL;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'Id');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] ALTER COLUMN [Id] uniqueidentifier NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'Kind');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] ALTER COLUMN [Kind] nvarchar(20) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [PK_CustomsFinanceRequests] PRIMARY KEY ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceApprovalBatches] (
        [Id] uniqueidentifier NOT NULL,
        [ReferenceNumber] nvarchar(40) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [ApprovedAtUtc] datetime2 NOT NULL,
        [ApprovedByUserId] nvarchar(128) NULL,
        [ApprovedByName] nvarchar(200) NOT NULL,
        [Note] nvarchar(500) NULL,
        [ShipmentCount] int NOT NULL,
        [TotalEgp] decimal(18,2) NULL,
        [TotalEur] decimal(18,2) NULL,
        [TotalUsd] decimal(18,2) NULL,
        [ExtraTotalsJson] nvarchar(max) NULL,
        CONSTRAINT [PK_CustomsFinanceApprovalBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsFinanceApprovalBatches_Kind] CHECK ([Kind] IN ('Arrival', 'Release'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceExtraAmounts] (
        [Id] uniqueidentifier NOT NULL,
        [FinanceRequestId] uniqueidentifier NOT NULL,
        [CurrencyCode] nvarchar(10) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_CustomsFinanceExtraAmounts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsFinanceExtraAmounts_Amount] CHECK ([Amount] >= 0),
        CONSTRAINT [FK_CustomsFinanceExtraAmounts_CustomsFinanceRequests_FinanceRequestId] FOREIGN KEY ([FinanceRequestId]) REFERENCES [customs].[CustomsFinanceRequests] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceApprovalBatchItems] (
        [Id] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [ShipmentId] uniqueidentifier NOT NULL,
        [ShipmentNumber] nvarchar(120) NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [Mbl] nvarchar(120) NOT NULL,
        [ShippingLine] nvarchar(200) NULL,
        [ItemName] nvarchar(150) NULL,
        [ReferenceDate] date NULL,
        [Egp] decimal(18,2) NULL,
        [Eur] decimal(18,2) NULL,
        [Usd] decimal(18,2) NULL,
        [ExtraAmountsJson] nvarchar(max) NULL,
        CONSTRAINT [PK_CustomsFinanceApprovalBatchItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomsFinanceApprovalBatchItems_CustomsFinanceApprovalBatches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [customs].[CustomsFinanceApprovalBatches] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceRequests_Kind_Status_DeferredUntilDate] ON [customs].[CustomsFinanceRequests] ([Kind], [Status], [DeferredUntilDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceRequests_ShipmentId_Kind] ON [customs].[CustomsFinanceRequests] ([ShipmentId], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Kind] CHECK ([Kind] IN (''Arrival'', ''Release''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Status] CHECK ([Status] IN (''Pending'', ''Approved'', ''Deferred'', ''OnHold'', ''Draft'', ''Disbursed''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceApprovalBatches_Kind_ApprovedAtUtc] ON [customs].[CustomsFinanceApprovalBatches] ([Kind], [ApprovedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceApprovalBatches_ReferenceNumber] ON [customs].[CustomsFinanceApprovalBatches] ([ReferenceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceApprovalBatchItems_BatchId] ON [customs].[CustomsFinanceApprovalBatchItems] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceApprovalBatchItems_ShipmentId] ON [customs].[CustomsFinanceApprovalBatchItems] ([ShipmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceExtraAmounts_FinanceRequestId_CurrencyCode] ON [customs].[CustomsFinanceExtraAmounts] ([FinanceRequestId], [CurrencyCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130092957_UpgradeCustomsFinanceArrivalRelease'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130092957_UpgradeCustomsFinanceArrivalRelease', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT [CK_OceanImportDetails_ClearanceType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT [CK_OceanExportDetails_ClearanceType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT [CK_OceanExportDetails_CustomsArea];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'ClearanceType');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [customs].[OceanImportDetails] ALTER COLUMN [ClearanceType] nvarchar(40) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'Final' WHERE [ClearanceType] = 'Import';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_ClearanceType] CHECK ([ClearanceType] IN (''Final'', ''Transit'', ''Drawback'', ''TemporaryAdmission'', ''Personal'', ''Exemptions'', ''CustomsSuspense'', ''RepairAndReturn'', ''DisplayAndReturn''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    EXEC sp_rename N'[customs].[OceanExportDetails].[ClearanceType]', N'CertificationType', 'COLUMN';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] ADD [ClearanceType] nvarchar(40) NOT NULL DEFAULT N'Final';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanExportDetails]') AND [c].[name] = N'ClearanceType');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT ' + @var6 + ';');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanExportDetails] ADD CONSTRAINT [CK_OceanExportDetails_CertificationType] CHECK ([CertificationType] IN (''Certificate'', ''Bosla''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanExportDetails] ADD CONSTRAINT [CK_OceanExportDetails_ClearanceType] CHECK ([ClearanceType] IN (''Final'', ''Transit'', ''Drawback'', ''TemporaryAdmission'', ''Personal'', ''Exemptions'', ''CustomsSuspense'', ''RepairAndReturn'', ''DisplayAndReturn''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanExportDetails] ADD CONSTRAINT [CK_OceanExportDetails_CustomsArea] CHECK ([CertificationType] = ''Bosla'' OR ([CertificationType] = ''Certificate'' AND ([CustomsArea] IS NULL OR [CustomsArea] = '''')))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130114604_UpdateCustomsClearanceAndCertificationTypes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130114604_UpdateCustomsClearanceAndCertificationTypes', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130140308_AddCustomsShipmentCreatedBy'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CreatedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130140308_AddCustomsShipmentCreatedBy'
)
BEGIN
    ALTER TABLE [customs].[CustomsShipments] ADD [CreatedByUserId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130140308_AddCustomsShipmentCreatedBy'
)
BEGIN
    CREATE INDEX [IX_CustomsShipments_IsDeleted_ReportType_Status_CreatedByUserId] ON [customs].[CustomsShipments] ([IsDeleted], [ReportType], [Status], [CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130140308_AddCustomsShipmentCreatedBy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130140308_AddCustomsShipmentCreatedBy', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT [CK_OceanImportDetails_ClearanceType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] DROP CONSTRAINT [CK_OceanExportDetails_ClearanceType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    UPDATE [customs].[OceanImportDetails] SET [ClearanceType] = 'Temporary' WHERE [ClearanceType] = 'TemporaryAdmission';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    UPDATE [customs].[OceanExportDetails] SET [ClearanceType] = 'Temporary' WHERE [ClearanceType] = 'TemporaryAdmission';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_ClearanceType] CHECK ([ClearanceType] IN (''Final'', ''Transit'', ''Drawback'', ''Temporary'', ''Personal'', ''Exemptions'', ''CustomsSuspense'', ''RepairAndReturn'', ''DisplayAndReturn''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanExportDetails] ADD CONSTRAINT [CK_OceanExportDetails_ClearanceType] CHECK ([ClearanceType] IN (''Final'', ''Transit'', ''Drawback'', ''Temporary'', ''Personal'', ''Exemptions'', ''CustomsSuspense'', ''RepairAndReturn'', ''DisplayAndReturn''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130150000_RenameTemporaryAdmissionClearanceType'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130150000_RenameTemporaryAdmissionClearanceType', N'10.0.12');
END;

COMMIT;
GO



/* ===========================================================================
   Added by update-db-scripts.ps1: 2026-12-02 13:18:12
   =========================================================================== */

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceRequestItems] (
        [Id] uniqueidentifier NOT NULL,
        [FinanceRequestId] uniqueidentifier NOT NULL,
        [Ordinal] int NOT NULL,
        [ItemName] nvarchar(150) NOT NULL,
        [Egp] decimal(18,2) NULL,
        [Eur] decimal(18,2) NULL,
        [Usd] decimal(18,2) NULL,
        CONSTRAINT [PK_CustomsFinanceRequestItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsFinanceRequestItems_Egp] CHECK ([Egp] IS NULL OR [Egp] >= 0),
        CONSTRAINT [CK_CustomsFinanceRequestItems_Eur] CHECK ([Eur] IS NULL OR [Eur] >= 0),
        CONSTRAINT [CK_CustomsFinanceRequestItems_Ordinal] CHECK ([Ordinal] >= 1),
        CONSTRAINT [CK_CustomsFinanceRequestItems_Usd] CHECK ([Usd] IS NULL OR [Usd] >= 0),
        CONSTRAINT [FK_CustomsFinanceRequestItems_CustomsFinanceRequests_FinanceRequestId] FOREIGN KEY ([FinanceRequestId]) REFERENCES [customs].[CustomsFinanceRequests] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceRequestItems_FinanceRequestId_Ordinal] ON [customs].[CustomsFinanceRequestItems] ([FinanceRequestId], [Ordinal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    CREATE TABLE [customs].[CustomsFinanceApprovalBatchItemLines] (
        [Id] uniqueidentifier NOT NULL,
        [BatchItemId] uniqueidentifier NOT NULL,
        [Ordinal] int NOT NULL,
        [ItemName] nvarchar(150) NULL,
        [Egp] decimal(18,2) NULL,
        [Eur] decimal(18,2) NULL,
        [Usd] decimal(18,2) NULL,
        [ExtraAmountsJson] nvarchar(max) NULL,
        CONSTRAINT [PK_CustomsFinanceApprovalBatchItemLines] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CustomsFinanceApprovalBatchItemLines_Ordinal] CHECK ([Ordinal] >= 1),
        CONSTRAINT [FK_CustomsFinanceApprovalBatchItemLines_CustomsFinanceApprovalBatchItems_BatchItemId] FOREIGN KEY ([BatchItemId]) REFERENCES [customs].[CustomsFinanceApprovalBatchItems] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceApprovalBatchItemLines_BatchItemId_Ordinal] ON [customs].[CustomsFinanceApprovalBatchItemLines] ([BatchItemId], [Ordinal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN

    EXEC(N'
    INSERT INTO [customs].[CustomsFinanceRequestItems] ([Id], [FinanceRequestId], [Ordinal], [ItemName], [Egp], [Eur], [Usd])
    SELECT NEWID(), r.[Id], 1,
           CASE WHEN r.[Kind] = ''Arrival'' THEN ''DTHC''
                ELSE COALESCE(NULLIF(LTRIM(RTRIM(r.[ItemName])), ''''), ''Other'') END,
           r.[Egp], r.[Eur], r.[Usd]
    FROM [customs].[CustomsFinanceRequests] r
    WHERE r.[Kind] = ''Arrival''
       OR NULLIF(LTRIM(RTRIM(r.[ItemName])), '''') IS NOT NULL
       OR r.[Egp] IS NOT NULL OR r.[Eur] IS NOT NULL OR r.[Usd] IS NOT NULL
       OR EXISTS (SELECT 1 FROM [customs].[CustomsFinanceExtraAmounts] e WHERE e.[FinanceRequestId] = r.[Id]);
    ')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceExtraAmounts] DROP CONSTRAINT [FK_CustomsFinanceExtraAmounts_CustomsFinanceRequests_FinanceRequestId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceExtraAmounts] ADD [FinanceRequestItemId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN

    EXEC(N'
    UPDATE e
    SET e.[FinanceRequestItemId] = i.[Id]
    FROM [customs].[CustomsFinanceExtraAmounts] e
    INNER JOIN [customs].[CustomsFinanceRequestItems] i
        ON i.[FinanceRequestId] = e.[FinanceRequestId] AND i.[Ordinal] = 1;

    -- Safety net: an extra whose request no longer exists cannot be kept (the FK cascade would have removed it anyway).
    DELETE FROM [customs].[CustomsFinanceExtraAmounts] WHERE [FinanceRequestItemId] IS NULL;
    ')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DROP INDEX [UX_CustomsFinanceExtraAmounts_FinanceRequestId_CurrencyCode] ON [customs].[CustomsFinanceExtraAmounts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceExtraAmounts]') AND [c].[name] = N'FinanceRequestId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceExtraAmounts] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [customs].[CustomsFinanceExtraAmounts] DROP COLUMN [FinanceRequestId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceExtraAmounts]') AND [c].[name] = N'FinanceRequestItemId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceExtraAmounts] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [customs].[CustomsFinanceExtraAmounts] ALTER COLUMN [FinanceRequestItemId] uniqueidentifier NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceExtraAmounts_FinanceRequestItemId_CurrencyCode] ON [customs].[CustomsFinanceExtraAmounts] ([FinanceRequestItemId], [CurrencyCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceExtraAmounts] ADD CONSTRAINT [FK_CustomsFinanceExtraAmounts_CustomsFinanceRequestItems_FinanceRequestItemId] FOREIGN KEY ([FinanceRequestItemId]) REFERENCES [customs].[CustomsFinanceRequestItems] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN

    EXEC(N'
    INSERT INTO [customs].[CustomsFinanceApprovalBatchItemLines] ([Id], [BatchItemId], [Ordinal], [ItemName], [Egp], [Eur], [Usd], [ExtraAmountsJson])
    SELECT NEWID(), bi.[Id], 1,
           CASE WHEN b.[Kind] = ''Arrival'' THEN ''DTHC'' ELSE bi.[ItemName] END,
           bi.[Egp], bi.[Eur], bi.[Usd], bi.[ExtraAmountsJson]
    FROM [customs].[CustomsFinanceApprovalBatchItems] bi
    INNER JOIN [customs].[CustomsFinanceApprovalBatches] b ON b.[Id] = bi.[BatchId];
    ')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Egp];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Eur];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Usd];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'Egp');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP COLUMN [Egp];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'Eur');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP COLUMN [Eur];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'Usd');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP COLUMN [Usd];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceRequests]') AND [c].[name] = N'ItemName');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP COLUMN [ItemName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[CustomsFinanceApprovalBatchItems]') AND [c].[name] = N'ItemName');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [customs].[CustomsFinanceApprovalBatchItems] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [customs].[CustomsFinanceApprovalBatchItems] DROP COLUMN [ItemName];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202111634_AddCustomsFinanceRequestItems'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202111634_AddCustomsFinanceRequestItems', N'10.0.12');
END;

COMMIT;
GO



/* ===========================================================================
   Added by update-db-scripts.ps1: 2026-12-03 15:45:32
   =========================================================================== */

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_OceanImportDetails_AcidNumber] ON [customs].[OceanImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_OceanImportDetails_Hbl] ON [customs].[OceanImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_OceanImportDetails_Mbl] ON [customs].[OceanImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_OceanExportDetails_BookingNumber] ON [customs].[OceanExportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_OceanExportDetails_CommercialInvoiceNumber] ON [customs].[OceanExportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    DROP INDEX [UX_DomesticImportDetails_CommercialInvoiceNumber] ON [customs].[DomesticImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    ALTER TABLE [customs].[OceanExportDetails] ADD [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    ALTER TABLE [customs].[DomesticImportDetails] ADD [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN

    -- EXEC: IsDeleted is added in this same batch, so the UPDATE must compile only when it runs.
    EXEC(N'
    UPDATE d SET d.IsDeleted = 1 FROM customs.OceanImportDetails d
        INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;
    UPDATE d SET d.IsDeleted = 1 FROM customs.OceanExportDetails d
        INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;
    UPDATE d SET d.IsDeleted = 1 FROM customs.DomesticImportDetails d
        INNER JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId WHERE s.IsDeleted = 1;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_AcidNumber] ON [customs].[OceanImportDetails] ([AcidNumber]) WHERE [IsDeleted] = 0 AND [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_Hbl] ON [customs].[OceanImportDetails] ([Hbl]) WHERE [IsDeleted] = 0 AND [Hbl] IS NOT NULL AND [Hbl] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportDetails_Mbl] ON [customs].[OceanImportDetails] ([Mbl]) WHERE [IsDeleted] = 0 AND [Mbl] IS NOT NULL AND [Mbl] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanExportDetails_BookingNumber] ON [customs].[OceanExportDetails] ([BookingNumber]) WHERE [IsDeleted] = 0 AND [BookingNumber] IS NOT NULL AND [BookingNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanExportDetails_CommercialInvoiceNumber] ON [customs].[OceanExportDetails] ([CommercialInvoiceNumber]) WHERE [IsDeleted] = 0 AND [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_DomesticImportDetails_CommercialInvoiceNumber] ON [customs].[DomesticImportDetails] ([CommercialInvoiceNumber]) WHERE [IsDeleted] = 0 AND [CommercialInvoiceNumber] IS NOT NULL AND [CommercialInvoiceNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202145923_CustomsDetailsIsDeletedForReuse'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202145923_CustomsDetailsIsDeletedForReuse', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134302_RemoveCustomsFinanceOnHold'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] DROP CONSTRAINT [CK_CustomsFinanceRequests_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134302_RemoveCustomsFinanceOnHold'
)
BEGIN
    UPDATE [customs].[CustomsFinanceRequests] SET [Status] = 'Pending', [DeferredUntilDate] = NULL, [Note] = NULL, [UpdatedAtUtc] = SYSUTCDATETIME() WHERE [Status] = 'OnHold';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134302_RemoveCustomsFinanceOnHold'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_Status] CHECK ([Status] IN (''Pending'', ''Approved'', ''Deferred'', ''Draft'', ''Disbursed''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203134302_RemoveCustomsFinanceOnHold'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203134302_RemoveCustomsFinanceOnHold', N'10.0.12');
END;

COMMIT;
GO



/* ===========================================================================
   Added by update-db-scripts.ps1: 2026-12-07 09:40:38
   =========================================================================== */

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207073801_AddCustomsFinanceReturned'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [ReturnedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207073801_AddCustomsFinanceReturned'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [ReturnedByName] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207073801_AddCustomsFinanceReturned'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207073801_AddCustomsFinanceReturned', N'10.0.12');
END;

COMMIT;
GO



/* ===========================================================================
   Added by update-db-scripts.ps1: 2026-12-09 12:29:56
   =========================================================================== */

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207155341_AddCustomsClientFactories'
)
BEGIN
    CREATE TABLE [customs].[CustomsClientFactories] (
        [Id] uniqueidentifier NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_CustomsClientFactories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207155341_AddCustomsClientFactories'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CustomsClientFactories_ClientId_Name] ON [customs].[CustomsClientFactories] ([ClientId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207155341_AddCustomsClientFactories'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207155341_AddCustomsClientFactories', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [ShipmentType] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] ADD [StorageFreeTime] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    ALTER TABLE [customs].[CustomsUpdateLogs] ADD [HouseId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE TABLE [customs].[OceanImportHouses] (
        [Id] uniqueidentifier NOT NULL,
        [ShipmentId] uniqueidentifier NOT NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        [Ordinal] smallint NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [FactoryId] uniqueidentifier NULL,
        [AcidNumber] nvarchar(19) NULL,
        [CertificateNumber] nvarchar(120) NULL,
        [Track] nvarchar(30) NULL,
        [CustomsDeclarations] nvarchar(500) NULL,
        [Hbl] nvarchar(120) NULL,
        [Commodity] nvarchar(500) NULL,
        [MissingDocs] nvarchar(2000) NULL,
        [InspectionDate] date NULL,
        [CurrentStage] nvarchar(200) NULL,
        [LatestUpdate] nvarchar(max) NULL,
        CONSTRAINT [PK_OceanImportHouses] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OceanImportHouses_AcidNumber] CHECK ([AcidNumber] IS NULL OR (LEN([AcidNumber]) = 19 AND [AcidNumber] NOT LIKE '%[^0-9]%')),
        CONSTRAINT [CK_OceanImportHouses_Ordinal] CHECK ([Ordinal] >= 1),
        CONSTRAINT [CK_OceanImportHouses_Track] CHECK ([Track] IS NULL OR [Track] IN ('Blue', 'Yellow', 'Green', 'Red', 'GreenImports')),
        CONSTRAINT [FK_OceanImportHouses_CustomsClientFactories_FactoryId] FOREIGN KEY ([FactoryId]) REFERENCES [customs].[CustomsClientFactories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OceanImportHouses_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE TABLE [customs].[OceanImportSupplementary] (
        [ShipmentId] uniqueidentifier NOT NULL,
        [Incoterms] nvarchar(10) NULL,
        [Pol] nvarchar(200) NULL,
        [CustomsStartDate] date NULL,
        [CustomsReleasedDate] date NULL,
        [DeliverToFactoryDate] date NULL,
        [DthcPaidDate] date NULL,
        [Version] int NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] nvarchar(200) NULL,
        CONSTRAINT [PK_OceanImportSupplementary] PRIMARY KEY ([ShipmentId]),
        CONSTRAINT [FK_OceanImportSupplementary_CustomsShipments_ShipmentId] FOREIGN KEY ([ShipmentId]) REFERENCES [customs].[CustomsShipments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE TABLE [customs].[OceanImportDocsUpdates] (
        [Id] uniqueidentifier NOT NULL,
        [HouseId] uniqueidentifier NOT NULL,
        [UpdateText] nvarchar(4000) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [UpdatedBy] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_OceanImportDocsUpdates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OceanImportDocsUpdates_OceanImportHouses_HouseId] FOREIGN KEY ([HouseId]) REFERENCES [customs].[OceanImportHouses] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE TABLE [customs].[OceanImportHouseSupplementary] (
        [HouseId] uniqueidentifier NOT NULL,
        [Shipper] nvarchar(300) NULL,
        [Invoice] nvarchar(200) NULL,
        [CiValueUsd] decimal(15,2) NULL,
        [ReceivedDocs] nvarchar(2000) NULL,
        [ReceivedForm4Date] date NULL,
        [UnreceivedDocs] nvarchar(2000) NULL,
        CONSTRAINT [PK_OceanImportHouseSupplementary] PRIMARY KEY ([HouseId]),
        CONSTRAINT [CK_OceanImportHouseSupplementary_CiValueUsd] CHECK ([CiValueUsd] IS NULL OR [CiValueUsd] >= 0),
        CONSTRAINT [FK_OceanImportHouseSupplementary_OceanImportHouses_HouseId] FOREIGN KEY ([HouseId]) REFERENCES [customs].[OceanImportHouses] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_ShipmentType] CHECK ([ShipmentType] IS NULL OR [ShipmentType] IN (''BackToBack'', ''Direct'', ''Consolidation'', ''Lcl''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[OceanImportDetails] ADD CONSTRAINT [CK_OceanImportDetails_StorageFreeTime] CHECK ([StorageFreeTime] IS NULL OR [StorageFreeTime] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE INDEX [IX_CustomsUpdateLogs_HouseId] ON [customs].[CustomsUpdateLogs] ([HouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE INDEX [IX_OceanImportDocsUpdates_HouseId_UpdatedAtUtc] ON [customs].[OceanImportDocsUpdates] ([HouseId], [UpdatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE INDEX [IX_OceanImportHouses_CertificateNumber] ON [customs].[OceanImportHouses] ([CertificateNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE INDEX [IX_OceanImportHouses_ClientId] ON [customs].[OceanImportHouses] ([ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE INDEX [IX_OceanImportHouses_FactoryId] ON [customs].[OceanImportHouses] ([FactoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OceanImportHouses_ShipmentId_Ordinal] ON [customs].[OceanImportHouses] ([ShipmentId], [Ordinal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportHouses_AcidNumber] ON [customs].[OceanImportHouses] ([AcidNumber]) WHERE [IsDeleted] = 0 AND [AcidNumber] IS NOT NULL AND [AcidNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_OceanImportHouses_Hbl] ON [customs].[OceanImportHouses] ([Hbl]) WHERE [IsDeleted] = 0 AND [Hbl] IS NOT NULL AND [Hbl] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    ALTER TABLE [customs].[CustomsUpdateLogs] ADD CONSTRAINT [FK_CustomsUpdateLogs_OceanImportHouses_HouseId] FOREIGN KEY ([HouseId]) REFERENCES [customs].[OceanImportHouses] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    EXEC(N'
    INSERT INTO [customs].[OceanImportHouses]
        ([Id], [ShipmentId], [IsDeleted], [Ordinal], [ClientId], [FactoryId], [AcidNumber], [CertificateNumber],
         [Track], [CustomsDeclarations], [Hbl], [Commodity], [MissingDocs], [InspectionDate], [CurrentStage], [LatestUpdate])
    SELECT
        s.[Id], s.[Id], s.[IsDeleted], 1, s.[ClientId], NULL, d.[AcidNumber], s.[CertificateNumber],
        d.[Track], d.[CustomsDeclarations], d.[Hbl], d.[Commodity], d.[MissingDocs], d.[InspectionDate], d.[CurrentStage], s.[LatestUpdate]
    FROM [customs].[CustomsShipments] s
    INNER JOIN [customs].[OceanImportDetails] d ON d.[ShipmentId] = s.[Id]
    WHERE s.[ReportType] = N''OceanImport'';

    UPDATE l
    SET l.[HouseId] = h.[Id]
    FROM [customs].[CustomsUpdateLogs] l
    INNER JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = l.[ShipmentId];
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208090305_AddOceanImportHousesAndSupplementary'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208090305_AddOceanImportHousesAndSupplementary', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208100309_AllowRepeatedOceanImportCertificates'
)
BEGIN
    DROP INDEX [UX_CustomsShipments_ReportType_CertificateNumber] ON [customs].[CustomsShipments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208100309_AllowRepeatedOceanImportCertificates'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CustomsShipments_ReportType_CertificateNumber] ON [customs].[CustomsShipments] ([ReportType], [CertificateNumber]) WHERE [IsDeleted] = 0 AND [ReportType] <> ''OceanImport'' AND [CertificateNumber] IS NOT NULL AND [CertificateNumber] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208100309_AllowRepeatedOceanImportCertificates'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208100309_AllowRepeatedOceanImportCertificates', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    DROP INDEX [UX_CustomsFinanceRequests_ShipmentId_Kind] ON [customs].[CustomsFinanceRequests];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD [HouseId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceApprovalBatchItems] ADD [HouseId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    -- EXEC: HouseId is added in this same batch, so the UPDATE must compile only when it runs.
    EXEC(N'
    UPDATE r SET r.[HouseId] = h.[Id]
    FROM [customs].[CustomsFinanceRequests] r
    JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = r.[ShipmentId] AND h.[Ordinal] = 1
    WHERE r.[Kind] = ''Release'';
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    -- EXEC: HouseId is added in this same batch, so the UPDATE must compile only when it runs.
    EXEC(N'
    UPDATE i SET i.[HouseId] = h.[Id]
    FROM [customs].[CustomsFinanceApprovalBatchItems] i
    JOIN [customs].[CustomsFinanceApprovalBatches] b ON b.[Id] = i.[BatchId] AND b.[Kind] = ''Release''
    JOIN [customs].[OceanImportHouses] h ON h.[ShipmentId] = i.[ShipmentId] AND h.[Ordinal] = 1;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    CREATE INDEX [IX_CustomsFinanceRequests_HouseId] ON [customs].[CustomsFinanceRequests] ([HouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CustomsFinanceRequests_ShipmentId_Kind_HouseId] ON [customs].[CustomsFinanceRequests] ([ShipmentId], [Kind], [HouseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    EXEC(N'ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [CK_CustomsFinanceRequests_HouseId] CHECK (([Kind] = ''Arrival'' AND [HouseId] IS NULL) OR ([Kind] = ''Release'' AND [HouseId] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    ALTER TABLE [customs].[CustomsFinanceRequests] ADD CONSTRAINT [FK_CustomsFinanceRequests_OceanImportHouses_HouseId] FOREIGN KEY ([HouseId]) REFERENCES [customs].[OceanImportHouses] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208101002_AddHouseToReleaseFinance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208101002_AddHouseToReleaseFinance', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    EXEC(N'
    IF EXISTS (
        SELECT ShipmentId, AcidNumber, Hbl, CustomsDeclarations, Commodity, MissingDocs, Track, InspectionDate, CurrentStage
        FROM customs.OceanImportDetails
        EXCEPT
        SELECT ShipmentId, AcidNumber, Hbl, CustomsDeclarations, Commodity, MissingDocs, Track, InspectionDate, CurrentStage
        FROM customs.OceanImportHouses
        WHERE Ordinal = 1)
        THROW 50001, ''OceanImportDetails differs from the first house of at least one shipment.'', 1;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DROP INDEX [UX_OceanImportDetails_AcidNumber] ON [customs].[OceanImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DROP INDEX [UX_OceanImportDetails_Hbl] ON [customs].[OceanImportDetails];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT [CK_OceanImportDetails_AcidNumber];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT [CK_OceanImportDetails_Track];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'AcidNumber');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [AcidNumber];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'Commodity');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [Commodity];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'CurrentStage');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [CurrentStage];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'CustomsDeclarations');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [CustomsDeclarations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'Hbl');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [Hbl];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'InspectionDate');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [InspectionDate];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'MissingDocs');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [MissingDocs];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[customs].[OceanImportDetails]') AND [c].[name] = N'Track');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [customs].[OceanImportDetails] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [customs].[OceanImportDetails] DROP COLUMN [Track];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208120539_DropFirstHouseColumnsFromOceanImportDetails', N'10.0.12');
END;

COMMIT;
GO

