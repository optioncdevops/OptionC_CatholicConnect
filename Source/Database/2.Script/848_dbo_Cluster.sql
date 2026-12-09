-- Clusters (owner request 2026-12-08): a cluster is a group of parishes of one diocese, one of which is its main parish. It replaces the Diocese portal's "Cluster"
-- screens, which until now showed the mission parishes (a dbo.Parish row with MainParishId); mission parishes stay a Parish portal record and are untouched.
-- dbo.Cluster        one row per cluster: the diocese, the Id (Code, unique among the live clusters of the diocese), the name, the main parish and notes. Soft delete.
-- dbo.ClusterParish  the parishes of a cluster, the main parish included. A parish is in at most one cluster (UX_ClusterParish_ParishId); the rows of a deleted
--                    cluster are removed, so its parishes are free again.
-- dbo.PriestHistory.ClusterId  set on a posting made by Pastor Transfer to a cluster: the person serves the cluster's main parish (dbo.PriestHistory.ParishId) for the
--                    whole cluster. The open posting of a person tells the cluster he serves now. NULL for every other posting.
-- Diocese.CodeCounter: CodeKind 5 = cluster (the automatic Cluster Id, prefix Diocese.DioceseSetting.MissionParishPrefix, shown as "Cluster Id Prefix"); the check
--                    constraint is widened from 1..4 to 1..5.
-- The tables are in dbo because both the Diocese API (Diocese.usp_Cluster_Manage, Diocese.usp_PastorTransfer_Manage) and the Parish API (Parish.usp_ParishCluster_Get)
-- read them, as with dbo.Parish.
-- Indexes: UX_Cluster_DioceseId_Code (duplicate check), IX_Cluster_List (list by diocese, sorted by name), IX_Cluster_MainParishId (foreign key; main parish lookups),
-- PK_ClusterParish (parishes of a cluster), UX_ClusterParish_ParishId (one cluster per parish; the cluster of a parish), IX_PriestHistory_ClusterId_Open (clergy of a cluster).
-- Depends on: 003_dbo_Diocese.sql, 007_Diocese_Setting.sql, 013_dbo_Parish.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.Cluster', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cluster
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        DioceseId    int           NOT NULL,
        Code         nvarchar(20)  NOT NULL,
        Name         nvarchar(250) NOT NULL,
        MainParishId int           NOT NULL,
        Notes        nvarchar(max) NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_Cluster_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_Cluster_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_Cluster PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Cluster_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Cluster_Parish FOREIGN KEY (MainParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Cluster_DioceseId_Code ON dbo.Cluster (DioceseId, Code) WHERE IsDeleted = 0;
    CREATE INDEX IX_Cluster_List ON dbo.Cluster (DioceseId, Name) INCLUDE (Code, MainParishId) WHERE IsDeleted = 0;
    CREATE INDEX IX_Cluster_MainParishId ON dbo.Cluster (MainParishId) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.ClusterParish', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClusterParish
    (
        ClusterId int          NOT NULL,
        ParishId  int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_ClusterParish_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ClusterParish PRIMARY KEY CLUSTERED (ClusterId, ParishId),
        CONSTRAINT FK_ClusterParish_Cluster FOREIGN KEY (ClusterId) REFERENCES dbo.Cluster (Id),
        CONSTRAINT FK_ClusterParish_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_ClusterParish_ParishId ON dbo.ClusterParish (ParishId) INCLUDE (ClusterId);
END
GO

IF COL_LENGTH(N'dbo.PriestHistory', N'ClusterId') IS NULL
    ALTER TABLE dbo.PriestHistory ADD ClusterId int NULL;
GO

IF OBJECT_ID(N'dbo.FK_PriestHistory_Cluster', N'F') IS NULL
    ALTER TABLE dbo.PriestHistory WITH CHECK ADD CONSTRAINT FK_PriestHistory_Cluster FOREIGN KEY (ClusterId) REFERENCES dbo.Cluster (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.PriestHistory') AND name = N'IX_PriestHistory_ClusterId_Open')
    CREATE INDEX IX_PriestHistory_ClusterId_Open ON dbo.PriestHistory (ClusterId) INCLUDE (UserId, ParishId, RoleId, IsParishPriest, DateFrom) WHERE DateTo IS NULL AND ClusterId IS NOT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Diocese.CodeCounter')
                                                  AND definition NOT LIKE N'%(5)%')
    ALTER TABLE Diocese.CodeCounter DROP CONSTRAINT CK_CodeCounter_CodeKind;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Diocese.CodeCounter'))
    ALTER TABLE Diocese.CodeCounter WITH CHECK ADD CONSTRAINT CK_CodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 5);
GO
