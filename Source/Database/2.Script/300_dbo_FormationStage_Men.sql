-- Religious Congregations, phase RC3 (Doc/Migration/ReligiousCongregation/README.md decision RC9, section 5.1): three new formation stages of men in the global lookup
-- dbo.FormationStage (script 071), fixed ids, IsForWomen = 0:
--   15 Temporary Professed, 16 Perpetually Professed, 17 Diaconate.
-- Who reads them (no code change needed, checked in RC3): dbo.usp_ReligiousPerson_Manage action 6 offers IsForWomen = 0 stages to the Religious Men (8) and Seminarians (35)
-- pages and IsForWomen = 1 stages to Religious Women (9), and its save accepts only the stages of the page's type; Diocese.usp_Person_Manage (Pastors) offers and accepts the
-- IsForWomen = 0 stages; dbo.usp_CongregationFormation_Manage (script 301) reads them for the Formation tab. No row is changed except these three.
-- Numbered from 300 (BUILD-BRIEF section 2: this branch's 142 to 160 clashed by number with origin/dev and origin/dev_event; renamed 460 to 478 at the merge of dev, 2026-11-23). Depends on: 071_dbo_ReligiousLookups.sql.
-- Safe to run more than once (MERGE on the fixed ids). Run with sqlcmd -C -I -b.

MERGE dbo.FormationStage AS target
USING (VALUES
    (15, N'Temporary Professed', 0), (16, N'Perpetually Professed', 0), (17, N'Diaconate', 0)
) AS source (Id, Name, IsForWomen)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.IsForWomen <> source.IsForWomen OR target.IsActive <> 1) THEN UPDATE SET Name = source.Name, IsForWomen = source.IsForWomen, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, IsForWomen) VALUES (source.Id, source.Name, source.IsForWomen);
GO
