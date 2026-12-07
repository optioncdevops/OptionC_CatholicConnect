-- Seminary Portal: the fixed formation stages (URD section 5) and the mapping of the existing stage list dbo.FormationStage to them (URD section 5.6).
-- Depends on 612 (schema) and on dbo.FormationStage (read only: referenced, never changed). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Tables
--   Seminary.Stage      the four PPF stages, plus 5 Minor Seminary Pathway (a separate early pathway, IsPpfStage = 0; a minor seminarian has no PPF stage until he moves on). Fixed list: not edited by a seminary.
--                       1 Propaedeutic, 2 Discipleship, 3 Configuration, 4 Vocational Synthesis, 5 Minor Seminary Pathway.
--   Seminary.StageMap   one row per mapped value of dbo.FormationStage: Minor Seminary (1) -> 5, Philosophy (2) -> 2, Regency (3) -> 3 (Pastoral Year inside Configuration), Theology (4) -> 3,
--                       Diaconate (17) -> 4. The religious stages (Postulancy, Novitiate, vows) are not mapped: the congregation keeps them, shown next to the PPF stage (URD 5.7).
--                       The mapping is "to confirm with the project lead" (URD 12.3 item 3).

IF OBJECT_ID(N'Seminary.Stage', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Stage
    (
        Id          tinyint       NOT NULL,
        Name        nvarchar(60)  NOT NULL,
        SortOrder   tinyint       NOT NULL,
        IsPpfStage  bit           NOT NULL,
        IsActive    bit           NOT NULL CONSTRAINT DF_Stage_IsActive DEFAULT (1),
        CONSTRAINT PK_Stage PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_Stage_Name UNIQUE (Name)
    );
END
GO

MERGE Seminary.Stage AS t
USING (VALUES (CAST(1 AS tinyint), N'Propaedeutic',           CAST(1 AS tinyint), CAST(1 AS bit)),
              (2,                  N'Discipleship',           2,                  1),
              (3,                  N'Configuration',          3,                  1),
              (4,                  N'Vocational Synthesis',   4,                  1),
              (5,                  N'Minor Seminary Pathway', 0,                  0)) AS s (Id, Name, SortOrder, IsPpfStage)
    ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name OR t.SortOrder <> s.SortOrder OR t.IsPpfStage <> s.IsPpfStage) THEN
    UPDATE SET Name = s.Name, SortOrder = s.SortOrder, IsPpfStage = s.IsPpfStage
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, SortOrder, IsPpfStage) VALUES (s.Id, s.Name, s.SortOrder, s.IsPpfStage);
GO

IF OBJECT_ID(N'Seminary.StageMap', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.StageMap
    (
        FormationStageId int           NOT NULL,
        StageId          tinyint       NOT NULL,
        Note             nvarchar(100) NULL,
        CONSTRAINT PK_StageMap PRIMARY KEY CLUSTERED (FormationStageId),
        CONSTRAINT FK_StageMap_FormationStage FOREIGN KEY (FormationStageId) REFERENCES dbo.FormationStage (Id),
        CONSTRAINT FK_StageMap_Stage FOREIGN KEY (StageId) REFERENCES Seminary.Stage (Id)
    );
END
GO

-- Only the rows whose dbo.FormationStage value exists are mapped (the join keeps the script safe on a database where an id is missing).
MERGE Seminary.StageMap AS t
USING (SELECT m.FormationStageId, m.StageId, m.Note
       FROM (VALUES (1,  CAST(5 AS tinyint), N'Minor Seminary pathway'),
                    (2,  2,                  N'Philosophy'),
                    (3,  3,                  N'Regency: Pastoral Year inside Configuration'),
                    (4,  3,                  N'Theology'),
                    (17, 4,                  N'Diaconate')) AS m (FormationStageId, StageId, Note)
       JOIN dbo.FormationStage AS f ON f.Id = m.FormationStageId) AS s
    ON t.FormationStageId = s.FormationStageId
WHEN MATCHED AND (t.StageId <> s.StageId OR ISNULL(t.Note, N'') <> ISNULL(s.Note, N'')) THEN
    UPDATE SET StageId = s.StageId, Note = s.Note
WHEN NOT MATCHED BY TARGET THEN
    INSERT (FormationStageId, StageId, Note) VALUES (s.FormationStageId, s.StageId, s.Note);
GO
