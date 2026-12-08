-- Seminary Portal: the foreign key from Seminary.Seminary.InstitutionId to dbo.Institution.Id (decision IN18 of Doc/Migration/Institution/README.md; owner, 2026-11-30: the Seminary
-- Portal keeps its own seminary table in the Seminary schema and references the institution record of the same seminary, institution type 4 Seminary).
-- Depends on 614 (Seminary.Seminary.InstitutionId) and on dbo.Institution, which the Institution module creates (605_dbo_Institution.sql on the dev_institution branch, not applied
-- when this script was written). Changes no existing object: it only adds a constraint to a Seminary table, and only when dbo.Institution exists.
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. RUN IT AGAIN after the Institution scripts are applied: until dbo.Institution exists it prints a
-- message and does nothing.
-- The institution type (4 Seminary) cannot be held by a foreign key; the seminary procedure checks it when an InstitutionId is saved.

IF OBJECT_ID(N'dbo.Institution', N'U') IS NULL
    PRINT N'dbo.Institution does not exist yet: FK_Seminary_Institution not added. Run this script again after the Institution scripts.';
ELSE IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Seminary_Institution' AND parent_object_id = OBJECT_ID(N'Seminary.Seminary'))
    ALTER TABLE Seminary.Seminary ADD CONSTRAINT FK_Seminary_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id);
GO
