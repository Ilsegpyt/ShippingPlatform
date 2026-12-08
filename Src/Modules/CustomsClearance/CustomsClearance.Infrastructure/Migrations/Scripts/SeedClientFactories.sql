/* Midea / Haier clients: final names, abbreviations and factories.
   Run once per database, after AddCustomerAbbreviation and AddCustomsClientFactories. Safe to run again.
   Finds each client by its old or its new name and stops without changes unless it finds exactly one. */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Clients TABLE (Abbreviation nvarchar(20), OldName nvarchar(200), NewName nvarchar(200));
INSERT INTO @Clients VALUES
    (N'MEE', N'MIDEA ELECTRICS EGYPT', N'Midea Electric Egypt'),
    (N'MEK', N'MIDEA (EGYPT) KITCHEN AND WATER HEATER APPLIANCE CO. L.T.D', N'Midea (Egypt) Kitchen & Water Heater Appliance Co. Ltd'),
    (N'HEE', N'HAIER ELECTRIC EGYPT LIMITED L.L.C', N'HAIER ELECTRIC EGYPT LIMITED');

DECLARE @Factories TABLE (Abbreviation nvarchar(20), Name nvarchar(100));
INSERT INTO @Factories VALUES
    (N'MEE', N'REF'), (N'MEE', N'MOA'), (N'MEE', N'LAD'), (N'MEE', N'Heaters'), (N'MEE', N'FAN'), (N'MEE', N'BU'),
    (N'HEE', N'RAC'), (N'HEE', N'CAC'), (N'HEE', N'REF'), (N'HEE', N'TV'), (N'HEE', N'WM');

BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1
    FROM @Clients x
    LEFT JOIN dbo.Customers c ON c.IsDeleted = 0 AND c.CompanyName IN (x.OldName, x.NewName)
    GROUP BY x.Abbreviation
    HAVING COUNT(c.Id) <> 1)
    THROW 50001, 'Expected exactly one active client for each of MEE, MEK and HEE.', 1;

UPDATE c
SET CompanyName = x.NewName, Abbreviation = x.Abbreviation
FROM dbo.Customers c
JOIN @Clients x ON c.CompanyName IN (x.OldName, x.NewName)
WHERE c.IsDeleted = 0;

INSERT INTO customs.CustomsClientFactories (Id, ClientId, Name)
SELECT NEWID(), c.Id, f.Name
FROM @Factories f
JOIN dbo.Customers c ON c.Abbreviation = f.Abbreviation AND c.IsDeleted = 0
WHERE NOT EXISTS (SELECT 1 FROM customs.CustomsClientFactories e WHERE e.ClientId = c.Id AND e.Name = f.Name);

COMMIT TRANSACTION;

SELECT c.Abbreviation, c.CompanyName, STRING_AGG(f.Name, N', ') AS Factories
FROM dbo.Customers c
LEFT JOIN customs.CustomsClientFactories f ON f.ClientId = c.Id
WHERE c.Abbreviation IS NOT NULL
GROUP BY c.Abbreviation, c.CompanyName;
