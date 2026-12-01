-- Report Settings: two more certificate templates for each sacrament (owner request 2026-11-30), "Classic" and "Modern", beside the "Standard" layout of
-- 612_Parish_CertificateTemplate.sql. The layouts are the Report API reports Reports/SacramentCertificates/{Sacrament}/{Sacrament}{Template}CertificateReport;
-- the Report API picks them by the template code the certificate pages send (PrintCatalog.ClassicTemplate, ModernTemplate; LayoutFactory).
--   Classic   black-and-white engraved frame and emblem, an italic fill-in sentence ("This is to certify that ...").
--   Modern    red frame and coloured emblem, every value on its own captioned line.
-- Catalogue rows (Parish.CertificateTemplate): Id 5 to 12, SacramentType 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony; SortOrder 2 Classic,
-- 3 Modern (Standard is 1); IsDefault 0 (the Standard layout stays each sacrament's default, so no parish changes its print until it chooses). Inserted only
-- when the Id is missing; an existing row is left as it is (an administrator may have deactivated one).
-- Also corrects the description of the Standard Baptism row (Id 1): the parish seal was removed from the certificate on 2026-11-30.
-- No new object, procedure or ActionId: Parish.usp_CertificateTemplate_Manage (612) lists, saves and reads the new rows as it does the Standard ones.
-- Depends on: 612_Parish_CertificateTemplate.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

INSERT INTO Parish.CertificateTemplate (Id, SacramentType, Code, Name, Description, IsDefault, SortOrder, IsActive)
SELECT t.Id, t.SacramentType, t.Code, t.Name, t.Description, 0, t.SortOrder, 1
FROM (VALUES
    (5,  1, 'Classic', N'Classic', N'A black-and-white engraved A4 portrait certificate with a fill-in sentence.', 2),
    (6,  1, 'Modern',  N'Modern',  N'A red A4 portrait certificate with every detail on its own line.', 3),
    (7,  2, 'Classic', N'Classic', N'A black-and-white engraved A4 portrait certificate with a fill-in sentence.', 2),
    (8,  2, 'Modern',  N'Modern',  N'A red A4 portrait certificate with every detail on its own line.', 3),
    (9,  3, 'Classic', N'Classic', N'A black-and-white engraved A4 portrait certificate with a fill-in sentence.', 2),
    (10, 3, 'Modern',  N'Modern',  N'A red A4 portrait certificate with the parish header and every detail on its own line.', 3),
    (11, 4, 'Classic', N'Classic', N'A black-and-white engraved A4 portrait certificate with a fill-in sentence.', 2),
    (12, 4, 'Modern',  N'Modern',  N'A red A4 portrait certificate with the groom and the bride side by side.', 3)
) AS t (Id, SacramentType, Code, Name, Description, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM Parish.CertificateTemplate AS c WHERE c.Id = t.Id);
GO

UPDATE Parish.CertificateTemplate
SET Description = N'The decorated A4 landscape certificate.'
WHERE Id = 1 AND Description = N'The decorated A4 landscape certificate with the parish seal.';
GO
