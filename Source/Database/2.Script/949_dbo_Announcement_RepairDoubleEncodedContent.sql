-- Diocese Portal, Communication > Announcements (QA defect: special characters shown as &lt; codes in View and Edit, and the counter of one row read 1040/1000).
-- Diocese announcements saved before 2026-12-21, when the editor read a one-line text with character references as plain text, were stored encoded twice:
-- "a &amp;lt; b" instead of "a &lt; b". This decodes that second layer once, in Diocese announcements only (ParishId IS NULL); Parish announcements are not touched.
-- Only rows created and last saved before 2026-12-21 are repaired, so a reference a user typed on purpose after the fix is kept. A repaired row gets UpdatedAt,
-- which takes it out of the filter: safe to run more than once. Data only, no schema change. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;

UPDATE dbo.Announcement
SET Content = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(Content, N'&amp;lt;', N'&lt;'), N'&amp;gt;', N'&gt;'), N'&amp;quot;', N'&quot;'), N'&amp;#39;', N'&#39;'), N'&amp;amp;', N'&amp;'),
    UpdatedAt = SYSUTCDATETIME()
WHERE ParishId IS NULL
  AND IsDeleted = 0
  AND CreatedAt < '2026-12-21'
  AND (UpdatedAt IS NULL OR UpdatedAt < '2026-12-21')
  AND (Content LIKE N'%&amp;lt;%' OR Content LIKE N'%&amp;gt;%' OR Content LIKE N'%&amp;quot;%' OR Content LIKE N'%&amp;#39;%' OR Content LIKE N'%&amp;amp;%');

PRINT CONCAT(N'Repaired Diocese announcements: ', @@ROWCOUNT);
GO
