-- 765_JobPortal_InvitationBlock_FkName.sql
-- Job Portal, phase JP7 (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-14; standards review finding 6). 750 is applied and not edited.
--
-- Why: a foreign key is named FK_{Table}_{ReferencedTable} (the role name is used only where a table references the same table more than once, as
-- Invitation and TalentView reference JobPortal.Account); 750 named the one key of JobPortal.InvitationBlock to JobPortal.Account after the column's role
-- (FK_InvitationBlock_Seeker). Renamed to FK_InvitationBlock_Account; the definition (SeekerAccountId -> Account ON DELETE CASCADE) is unchanged.
-- Guarded: renamed only when the old name exists and the new one does not. Depends on: 750. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.FK_InvitationBlock_Seeker', N'F') IS NOT NULL AND OBJECT_ID(N'JobPortal.FK_InvitationBlock_Account', N'F') IS NULL
    EXEC sp_rename N'JobPortal.FK_InvitationBlock_Seeker', N'FK_InvitationBlock_Account', N'OBJECT';
GO
