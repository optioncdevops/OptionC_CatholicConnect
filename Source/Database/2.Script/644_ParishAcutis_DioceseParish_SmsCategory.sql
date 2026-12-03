-- Category (CustomersType) of the dioceses and parishes taken from SMS (owner request of 2026-12-02 and 2026-12-03: "only 11 are available, the others are
-- Non - Active Diocese, the same for the parish").
--
-- Source: the SMS database optionccom, dbo.Diocese.DioceseCategory (1 = active customer, 2 = non-customer, 3 = former; the SMS procedure
-- NewViper.DioceseDetailsList). On 2026-12-03 exactly 11 SMS dioceses have DioceseCategory 1; they are listed below by name (the names are the same in
-- dbo.Diocese of this database; dbo.LegacyDioceseXref is empty, so the name is the link). The list is written into this script so it does not depend on
-- the SMS database being on the same server.
--   SMS also has the Diocese of Brooklyn at DioceseCategory 4. It is not one of the 11, so it is Non - Active here: category 4 (Temporarily Closed) would also
--   set dbo.Diocese.IsClosed = 1 and close it on the Diocese portal.
--
-- 1. Every diocese that is not deleted: CustomersType 1 (Active Diocese) for the 11, 2 (Non - Active Diocese) for every other one.
-- 2. Every parish that is not deleted (main and mission parishes): CustomersType 1 (Active Parish) when its diocese is one of the 11, else 2 (Non - Active Parish).
-- dbo.Diocese.IsClosed stays 0 (it follows CustomersType = 4, which this script never sets). Only rows that are still at the default 1 move to 2, so a Former
-- or Temporarily Closed category chosen on the form is never overwritten.
-- Runs once: the extended property SmsCategoryApplied on dbo.Diocese marks it, so a later run does not undo an Active category chosen on the form since then.
-- No table, column, index or procedure. Depends on: 635_ParishAcutis_DioceseParish_CustomersType.sql (the columns). Safe to run more than once.
-- Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE major_id = OBJECT_ID(N'dbo.Diocese') AND minor_id = 0 AND name = N'SmsCategoryApplied')
BEGIN
    DECLARE @Active TABLE (Name nvarchar(250) NOT NULL PRIMARY KEY);
    INSERT INTO @Active (Name)
    VALUES (N'Archdiocese of Cincinnati'), (N'Archdiocese of Milwaukee'), (N'Archdiocese of Philadelphia'), (N'Diocese of Allentown'), (N'Diocese of Belleville'),
           (N'Diocese of Cleveland'), (N'Diocese of Jefferson City'), (N'Diocese of Peoria'), (N'Diocese of Pittsburgh'), (N'Diocese of Superior'), (N'Diocese of Toledo');

    BEGIN TRANSACTION;

    UPDATE d
    SET d.CustomersType = 2, d.UpdatedAt = SYSUTCDATETIME()
    FROM dbo.Diocese AS d
    WHERE d.IsDeleted = 0 AND d.CustomersType = 1
      AND NOT EXISTS (SELECT 1 FROM @Active AS a WHERE a.Name = d.Name);
    PRINT CONCAT(N'Dioceses moved to Non - Active: ', @@ROWCOUNT);

    UPDATE p
    SET p.CustomersType = 2, p.UpdatedAt = SYSUTCDATETIME()
    FROM dbo.Parish AS p
    INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
    WHERE p.IsDeleted = 0 AND p.CustomersType = 1
      AND NOT EXISTS (SELECT 1 FROM @Active AS a WHERE a.Name = d.Name);
    PRINT CONCAT(N'Parishes moved to Non - Active: ', @@ROWCOUNT);

    EXEC sys.sp_addextendedproperty @name = N'SmsCategoryApplied', @value = N'644', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'Diocese';

    COMMIT TRANSACTION;
END
ELSE
    PRINT N'Script 644 was already applied; nothing changed.';
GO
