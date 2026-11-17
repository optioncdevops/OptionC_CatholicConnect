-- Directory foundation of the Donor app (Donor phase 1, PHASE.md 2.1): the indexes the phase 1 lists rely on, the menu entries of the new
-- pages, and the table types (table-valued parameters) of the multi-row inputs. Every object is guarded, so the legacy rows stay.
--
-- Indexes (legacy tables, reused; created only when missing):
--   IX_Ref_DonorDetails_OrgId_DonorId            Donor.Ref_DonorDetails (OrgId, DonorId) INCLUDE (DMSRoleId, IsDMSAccess, IsDeleted, Isaccepted,
--                                                Issubscribed, JoinedOn, IsDMSRoleChanged): the members of one organisation (Donor.fn_OrganizationMember, 010)
--   IX_GroupsDetails_OrgId_IsDeleted             Donor.GroupsDetails (OrgId, IsDeleted): the groups of one organisation (Donor.usp_Donor_Manage 9)
--   IX_GroupsDetails_CreatedBy                   Donor.GroupsDetails (CreatedBy): the groups a donor created (slice B, 012)
--   IX_DonorGroupMembers_GroupId_StatusId        Donor.DonorGroupMembers (GroupId, StatusId) INCLUDE (DonorId, IsDeleted, IsGroupAdmin): members of a group
--   IX_DonorGroupMembers_DonorId_StatusId        Donor.DonorGroupMembers (DonorId, StatusId): the groups of a donor (slice B)
--   IX_DonorGroupMembers_Email_Pending           Donor.DonorGroupMembers (Email) WHERE DonorId = 0: pending invitations of unknown e-mails (slice B)
--   IX_Ref_NewGroupMemberDetails_GroupId         Donor.Ref_NewGroupMemberDetails (GroupId) (slice B)
--   IX_LastImporteddonors_OrgId                  Donor.LastImporteddonors (OrgId): the revert list of one organisation (slice B, 011)
--   IX_Organizations_SchoolEMail                 dbo.Organizations (SchoolEMail): the organisation e-mail check of Donor.usp_Organization_Manage 1 (009)
-- The filtered index needs QUOTED_IDENTIFIER ON in every session that writes Donor.DonorGroupMembers (sqlcmd -I, every new Donor procedure).
--
-- Menu (Donor.Menu_List, MERGE on (RoleId, Menu_Id) like 003):
--   SuperAdmin 109 'Organizations' /organizations (building), child of 102 Administration.
--   Admin      223 'Donor Rights'  /donor-rights  (shield-check), child of 202 Administration (the legacy page had no menu entry).
--   SuperAdmin 105 'General Settings' marked IsDeleted = 1 (the group chat it configured is dropped). Re-running 003 would bring it back:
--   run 008 again after 003.
--
-- Table types (created only when missing; a table type cannot be altered, a change is a new type):
--   Donor.OrganizationAccessList (OrganizationId int, IsDMSAccess bit)   Donor.usp_Organization_Manage 7
--   Donor.DonorAccessList (UserId int, IsDMSAccess bit)                  Donor.usp_Donor_Manage 8
--   Donor.DonorImportRow (19 typed columns of the import template, PHASE.md 2.4)   Donor.usp_DonorImport_Manage 7 (slice B, 011)
--   Donor.GroupMemberList (Email varchar(50), IsGroupAdmin bit, RelationType int NULL)   Donor.usp_Group_Manage 7 (slice B, 012)
--   Donor.IdList (Id int)                                                 any procedure that takes a list of ids
--
-- ActionIds: none. Plan check: see the procedures that use the indexes (009, 010). Depends on: 003 (the menu). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_DonorDetails_OrgId_DonorId' AND object_id = OBJECT_ID(N'Donor.Ref_DonorDetails'))
    CREATE INDEX IX_Ref_DonorDetails_OrgId_DonorId ON Donor.Ref_DonorDetails (OrgId, DonorId)
        INCLUDE (DMSRoleId, IsDMSAccess, IsDeleted, Isaccepted, Issubscribed, JoinedOn, IsDMSRoleChanged);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GroupsDetails_OrgId_IsDeleted' AND object_id = OBJECT_ID(N'Donor.GroupsDetails'))
    CREATE INDEX IX_GroupsDetails_OrgId_IsDeleted ON Donor.GroupsDetails (OrgId, IsDeleted);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GroupsDetails_CreatedBy' AND object_id = OBJECT_ID(N'Donor.GroupsDetails'))
    CREATE INDEX IX_GroupsDetails_CreatedBy ON Donor.GroupsDetails (CreatedBy);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonorGroupMembers_GroupId_StatusId' AND object_id = OBJECT_ID(N'Donor.DonorGroupMembers'))
    CREATE INDEX IX_DonorGroupMembers_GroupId_StatusId ON Donor.DonorGroupMembers (GroupId, StatusId) INCLUDE (DonorId, IsDeleted, IsGroupAdmin);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonorGroupMembers_DonorId_StatusId' AND object_id = OBJECT_ID(N'Donor.DonorGroupMembers'))
    CREATE INDEX IX_DonorGroupMembers_DonorId_StatusId ON Donor.DonorGroupMembers (DonorId, StatusId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonorGroupMembers_Email_Pending' AND object_id = OBJECT_ID(N'Donor.DonorGroupMembers'))
    CREATE INDEX IX_DonorGroupMembers_Email_Pending ON Donor.DonorGroupMembers (Email) WHERE DonorId = 0;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_NewGroupMemberDetails_GroupId' AND object_id = OBJECT_ID(N'Donor.Ref_NewGroupMemberDetails'))
    CREATE INDEX IX_Ref_NewGroupMemberDetails_GroupId ON Donor.Ref_NewGroupMemberDetails (GroupId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LastImporteddonors_OrgId' AND object_id = OBJECT_ID(N'Donor.LastImporteddonors'))
    CREATE INDEX IX_LastImporteddonors_OrgId ON Donor.LastImporteddonors (OrgId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Organizations_SchoolEMail' AND object_id = OBJECT_ID(N'dbo.Organizations'))
    CREATE INDEX IX_Organizations_SchoolEMail ON dbo.Organizations (SchoolEMail);
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

MERGE Donor.Menu_List WITH (HOLDLOCK) AS target
USING (VALUES
    (1, 109, 102, 'Organizations', '/organizations', 'building'),
    (2, 223, 202, 'Donor Rights',  '/donor-rights',  'shield-check')
) AS source (RoleId, Menu_Id, M_P_Id, Menu_Name, Routing, Icons)
ON target.RoleId = source.RoleId AND target.Menu_Id = source.Menu_Id
WHEN MATCHED AND (target.M_P_Id <> source.M_P_Id OR target.Menu_Name <> source.Menu_Name OR target.Routing <> source.Routing
                  OR ISNULL(target.Icons, '') <> source.Icons OR target.IsDeleted <> 0 OR target.Live_Flag <> 1 OR target.Staging_Flag <> 1) THEN
    UPDATE SET target.M_P_Id = source.M_P_Id, target.Menu_Name = source.Menu_Name, target.Routing = source.Routing, target.Icons = source.Icons,
               target.IsDeleted = 0, target.Live_Flag = 1, target.Staging_Flag = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Menu_Id, M_P_Id, RoleId, Menu_Name, Routing, Live_Flag, Staging_Flag, IsDeleted, Icons)
    VALUES (source.Menu_Id, source.M_P_Id, source.RoleId, source.Menu_Name, source.Routing, 1, 1, 0, source.Icons);

PRINT CONCAT(@@ROWCOUNT, ' menu row(s) inserted or brought back to the phase 1 values.');

UPDATE Donor.Menu_List SET IsDeleted = 1 WHERE RoleId = 1 AND Menu_Id = 105 AND IsDeleted = 0;
PRINT CONCAT(@@ROWCOUNT, ' General Settings row(s) marked deleted.');
GO

IF TYPE_ID(N'Donor.OrganizationAccessList') IS NULL
    CREATE TYPE Donor.OrganizationAccessList AS TABLE (OrganizationId int NOT NULL PRIMARY KEY, IsDMSAccess bit NOT NULL);

IF TYPE_ID(N'Donor.DonorAccessList') IS NULL
    CREATE TYPE Donor.DonorAccessList AS TABLE (UserId int NOT NULL PRIMARY KEY, IsDMSAccess bit NOT NULL);

IF TYPE_ID(N'Donor.DonorImportRow') IS NULL
    CREATE TYPE Donor.DonorImportRow AS TABLE
    (
        FirstName          varchar(50)  NOT NULL,
        LastName           varchar(50)  NOT NULL,
        Gender             int          NOT NULL,
        Email              varchar(50)  NOT NULL,
        DateOfBirth        date         NOT NULL,
        PhoneNumber        varchar(10)  NOT NULL,
        JoinDate           date         NULL,
        PhysicalAddress1   varchar(100) NULL,
        PhysicalAddress2   varchar(100) NULL,
        PhysicalCity       varchar(50)  NULL,
        StateAbbr          varchar(2)   NULL,
        PhysicalZipCode    varchar(10)  NULL,
        HomeNumber         varchar(10)  NULL,
        WorkNumber         varchar(10)  NULL,
        EducationLevel     varchar(250) NULL,
        CollegeAttended    varchar(250) NULL,
        HighSchoolAttended varchar(250) NULL,
        Occupation         varchar(250) NULL,
        Interests          varchar(250) NULL
    );

IF TYPE_ID(N'Donor.GroupMemberList') IS NULL
    CREATE TYPE Donor.GroupMemberList AS TABLE (Email varchar(50) NOT NULL, IsGroupAdmin bit NOT NULL, RelationType int NULL);

IF TYPE_ID(N'Donor.IdList') IS NULL
    CREATE TYPE Donor.IdList AS TABLE (Id int NOT NULL PRIMARY KEY);
GO
