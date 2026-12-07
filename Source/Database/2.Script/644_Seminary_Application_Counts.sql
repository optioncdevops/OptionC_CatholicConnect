-- Seminary Portal, module 3 (Admissions): the number of applications of the entered seminary by status, for the counts beside the tabs of the Admissions list. Read only: nothing is
-- written, no table, column or index is added. Depends on 616 (Seminary.Application, IX_Application_List). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema. The caller's seminary (@SeminaryId) comes from the token; the API checks the menu right
-- on Admissions (feature 2).
--
-- Seminary.usp_Application_Counts (one action, so no @ActionId): one row, AllCount and the count of each status: NewCount (1), MissingItemsCount (2), ReadyCount (3),
-- AcceptedCount (4), ReturnedCount (5). Deleted applications are not counted; a seminary with none gets a row of zeros.
-- Indexes relied on: IX_Application_List (SeminaryId, Status, ...): one seek on the seminary, grouped by the second key column.

CREATE OR ALTER PROCEDURE Seminary.usp_Application_Counts
    @SeminaryId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ISNULL(SUM(g.Total), 0)                               AS AllCount,
           ISNULL(SUM(CASE WHEN g.Status = 1 THEN g.Total END), 0) AS NewCount,
           ISNULL(SUM(CASE WHEN g.Status = 2 THEN g.Total END), 0) AS MissingItemsCount,
           ISNULL(SUM(CASE WHEN g.Status = 3 THEN g.Total END), 0) AS ReadyCount,
           ISNULL(SUM(CASE WHEN g.Status = 4 THEN g.Total END), 0) AS AcceptedCount,
           ISNULL(SUM(CASE WHEN g.Status = 5 THEN g.Total END), 0) AS ReturnedCount
    FROM (
        SELECT a.Status, COUNT(*) AS Total
        FROM Seminary.Application AS a
        WHERE a.SeminaryId = @SeminaryId AND a.IsDeleted = 0
        GROUP BY a.Status
    ) AS g;
END
GO
