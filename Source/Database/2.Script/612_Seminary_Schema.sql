-- Seminary Portal (Seminary_Portal_Requirements_Updated.docx v3.1): creates the schema of the Seminary service. Every Seminary Portal object lives in this schema; no existing object is changed.
-- Depends on: nothing. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
-- Scripts of the Seminary Portal, in run order: 612 schema, 613 stages, 614 seminary and staff, 615 master lists, 616 seminarians and admissions, 617 formation, 618 evaluations, 619 academics,
-- 620 internships, 621 milestones, 622 notifications and audit log.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Seminary')
    EXEC (N'CREATE SCHEMA Seminary AUTHORIZATION dbo');
GO
