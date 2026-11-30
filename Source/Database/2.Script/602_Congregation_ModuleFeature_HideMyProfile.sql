-- =============================================================================================================
-- Script      : 602_Congregation_ModuleFeature_HideMyProfile.sql
-- Database    : optionccom_parish
-- Schema      : Congregation
-- Purpose     : Takes "My Profile" (feature 11) out of the Congregation portal's sidebar (owner, 2026-11-26).
--               The menu (Congregation.usp_ModuleRight_Manage, script 442) lists only features with IsActive = 1;
--               the access check of a page does not read IsActive, so the profile page (/profile, with Change
--               Password) stays open from "Profile" in the header's user menu. The rights rows are kept.
--               An Administration header left with no entry for a role (a Local Superior) is dropped by the app.
-- Run order   : after 441_Congregation_ModuleFeature.sql. Re-running 441 would show the entry again (its MERGE sets
--               IsActive = 1): run this script after it.
-- Undo        : UPDATE Congregation.ModuleFeature SET IsActive = 1 WHERE Id = 11;
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- =============================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'Congregation.ModuleFeature', N'U') IS NULL
    THROW 50001, N'Congregation.ModuleFeature is missing: run 441_Congregation_ModuleFeature.sql first.', 1;

UPDATE Congregation.ModuleFeature
SET IsActive = 0
WHERE Id = 11
  AND IsActive = 1;
