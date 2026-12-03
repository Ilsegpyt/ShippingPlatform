-- One-time backfill: Ocean Import shipments that reached a stage from "Inspection has been completed" onward
-- without ever being suggested to FCL (they skipped the Inspection stage before the rule was widened).
-- Sets FclSuggestionStatus = 'Pending' so they appear in FCL Data Entry > Customs Suggestions.
--
-- Scope: OPEN, non-deleted shipments only (closed ones are history; include them only if you decide to).
-- Run against a restored backup first. Step 1 previews; step 2 updates inside a transaction that ROLLS BACK
-- by default — change ROLLBACK to COMMIT only after checking the counts.

DECLARE @Stages TABLE (Stage nvarchar(200) PRIMARY KEY);
INSERT INTO @Stages (Stage) VALUES
    (N'Inspection has been completed, and we are waiting for the inspection report to be Approved'),
    (N'Under Customs Pricing Procedures'),
    (N'Customs Pricing has been completed, and customs duties are pending approval.'),
    (N'Awaiting Client''s Confirmation of Customs Duties'),
    (N'The Duties have been Paid & Waiting for Release the Cargo'),
    (N'Storage charges have been paid, and the shipment is currently pending port release');

-- 1) Preview
SELECT s.Id, s.ShipmentNumber, s.Status, d.CurrentStage, d.FclSuggestionStatus
FROM customs.OceanImportDetails d
JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId
WHERE d.FclSuggestionStatus = 'None'
  AND d.IsDeleted = 0
  AND s.IsDeleted = 0
  AND s.Status = 'Open'
  AND LTRIM(RTRIM(d.CurrentStage)) IN (SELECT Stage FROM @Stages);

-- 2) Update
BEGIN TRANSACTION;

UPDATE d
SET d.FclSuggestionStatus = 'Pending',
    d.FclSuggestedAtUtc = SYSUTCDATETIME()
FROM customs.OceanImportDetails d
JOIN customs.CustomsShipments s ON s.Id = d.ShipmentId
WHERE d.FclSuggestionStatus = 'None'
  AND d.IsDeleted = 0
  AND s.IsDeleted = 0
  AND s.Status = 'Open'
  AND LTRIM(RTRIM(d.CurrentStage)) IN (SELECT Stage FROM @Stages);

SELECT @@ROWCOUNT AS RowsUpdated;

ROLLBACK TRANSACTION;   -- change to COMMIT TRANSACTION after verifying
