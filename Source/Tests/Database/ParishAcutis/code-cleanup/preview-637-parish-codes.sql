-- Read-only preview for script 637 (Parish codes with a doubled hyphen) and for the parishes with code 0. Changes nothing.
-- Run with: sqlcmd -C -I -b -d optionccom_parish -i preview-637-parish-codes.sql
SET NOCOUNT ON;

-- 1. How many parish codes hold two hyphens in a row, and what they would become (first 20).
SELECT COUNT(*) AS CodesWithDoubleHyphen FROM dbo.Parish WHERE Code LIKE N'%[-][-]%';
SELECT TOP (20) Id, DioceseId, Code AS CurrentCode, REPLACE(Code, N'--', N'-') AS WouldBecome FROM dbo.Parish WHERE Code LIKE N'%[-][-]%' ORDER BY Id;

-- 2. Rows script 637 would skip: the new code is already used by another live parish of the same diocese (expect no rows).
SELECT p.Id, p.DioceseId, p.Code AS CurrentCode, REPLACE(p.Code, N'--', N'-') AS WouldBecome
FROM dbo.Parish AS p
WHERE p.Code LIKE N'%[-][-]%' AND p.IsDeleted = 0
  AND EXISTS (SELECT 1 FROM dbo.Parish AS other WHERE other.Id <> p.Id AND other.DioceseId = p.DioceseId AND other.IsDeleted = 0 AND other.Code = REPLACE(p.Code, N'--', N'-'));

-- 3. Two rows of one diocese that would become the same code (expect no rows).
SELECT p.DioceseId, REPLACE(p.Code, N'--', N'-') AS WouldBecome, COUNT(*) AS Rows
FROM dbo.Parish AS p
WHERE p.Code LIKE N'%[-][-]%' AND p.IsDeleted = 0
GROUP BY p.DioceseId, REPLACE(p.Code, N'--', N'-')
HAVING COUNT(*) > 1;

-- 4. The parishes whose code is 0 (the grid showed "0"): with their diocese, address, administrator, pastor and the number of users, so they can be judged one by one. They are part of the
--    same import batch as every other parish, have an administrator account and a pastor, and (except the demo row) a real address: they are not removed by any script.
SELECT p.Id, p.Code, p.Name, d.Name AS Diocese, p.AddressLine1, p.Mobile, p.AdminUserId, p.PastorId, p.CreatedAt,
       (SELECT COUNT(*) FROM dbo.UserDetails AS u WHERE u.ParishId = p.Id) AS Users
FROM dbo.Parish AS p
INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
WHERE p.Code = N'0'
ORDER BY p.Id;
