-- Religious Congregations (owner decision 2026-11-24, option A): a diocese states in its Request New Congregation what the master must hold, so that Approve As New
-- no longer creates every congregation as Pontifical / Religious Institute (Doc/Migration/ReligiousCongregation/README.md section 5.3).
-- dbo.CongregationRequest gets three nullable columns, the values of dbo.Congregation (script 460):
--   CanonicalRight tinyint  1 Pontifical, 2 Diocesan (CHECK). Diocesan: the requesting diocese becomes the master's HomeDioceseId on approval (no column of its own).
--   InstituteForm  tinyint  1 Religious Institute, 2 Society Of Apostolic Life (CHECK).
--   IsClerical     bit      1 Clerical, 0 Lay; men only: NULL for a women's request (CHECK CongregationType = 1 OR IsClerical IS NULL, as CK_Congregation_IsClerical).
-- The rows that exist when the columns are added (and the requests script 470 made from Diocese.Institute) stay NULL = not stated: dbo.usp_CongregationRequest_Manage
-- version 4 (script 484) approves them as Pontifical / Religious Institute, as before. No index: the columns are read only with the row (list and get by id).
-- Depends on: 460_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF COL_LENGTH(N'dbo.CongregationRequest', N'CanonicalRight') IS NULL
    ALTER TABLE dbo.CongregationRequest ADD CanonicalRight tinyint NULL CONSTRAINT CK_CongregationRequest_CanonicalRight CHECK (CanonicalRight IN (1, 2));
GO

IF COL_LENGTH(N'dbo.CongregationRequest', N'InstituteForm') IS NULL
    ALTER TABLE dbo.CongregationRequest ADD InstituteForm tinyint NULL CONSTRAINT CK_CongregationRequest_InstituteForm CHECK (InstituteForm IN (1, 2));
GO

IF COL_LENGTH(N'dbo.CongregationRequest', N'IsClerical') IS NULL
    ALTER TABLE dbo.CongregationRequest ADD IsClerical bit NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CongregationRequest_IsClerical' AND parent_object_id = OBJECT_ID(N'dbo.CongregationRequest'))
    ALTER TABLE dbo.CongregationRequest WITH CHECK ADD CONSTRAINT CK_CongregationRequest_IsClerical CHECK (CongregationType = 1 OR IsClerical IS NULL);
GO
