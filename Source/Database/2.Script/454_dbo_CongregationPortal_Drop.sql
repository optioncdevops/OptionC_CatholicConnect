-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): drops the dbo copies of the Congregation portal procedures and of the scope function, which
-- scripts 443 to 453 re-created in the Congregation schema. Nothing calls them any more: the Congregation API names the Congregation.* objects (StoredProcedure.cs) and the
-- Diocese API no longer has the portal controllers; no other procedure references them (sys.sql_expression_dependencies checked 2026-11-23: only the portal procedures used the
-- function). The procedures are dropped before the function they read. The tables (dbo.CongregationUser, dbo.CongregationPasswordReset, ...), dbo.usp_CongregationUser_Manage
-- (also called by the ParishAcutis service) and dbo.usp_CongregationReport_Get (also called by the Diocese service) stay in dbo.
-- Depends on: 443 to 453. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.usp_CongregationAuthentication_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationAuthentication_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPasswordReset_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPasswordReset_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortal_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortal_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalHouse_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalHouse_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalMember_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalMember_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalFormation_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalFormation_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalAssignment_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalAssignment_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalAbsence_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalAbsence_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalWork_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalWork_Manage;
GO

IF OBJECT_ID(N'dbo.usp_CongregationPortalParish_Manage', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_CongregationPortalParish_Manage;
GO

IF OBJECT_ID(N'dbo.fn_CongregationPortalScope', N'IF') IS NOT NULL
    DROP FUNCTION dbo.fn_CongregationPortalScope;
GO
