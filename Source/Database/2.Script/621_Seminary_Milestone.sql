-- Seminary Portal: milestones. The seminarian's petition (Candidacy, Lector, Acolyte, Diaconate, Priesthood) with the facts the canonical checks need, the votes of Formators and Faculty,
-- the Admin recommendation, the sponsor decision (Sponsor Approval Authority), the dimissorial letter and the ceremony with the Ordaining Bishop, kept separate (canon 1012).
-- URD sections 7.9, 8.7; Fields and Pages section 7. Depends on 612 to 616. Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   Petition.Milestone         1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood.
--   Petition.Status            1 Petitioned, 2 Voting, 3 Sent To Sponsor, 4 Called, 5 Deferred, 6 Not Called, 7 Received (ceremony recorded).
--                              One open or received petition per seminarian and milestone (UX_Petition_Active); a Deferred or Not Called petition can be followed by a new one.
--   Petition.AdminRecommendation 1 Recommend, 2 Do Not Recommend.
--   Petition.SponsorAuthorityOffice 1 Diocesan Bishop, 2 Provincial (major superior).
--   PetitionVote.Vote          1 Recommend, 2 Do Not Recommend, 3 Abstain.
-- The canonical checks (earlier milestones received, age 23 / 25, six-month intervals, certificates, declaration of freedom, retreat, Candidacy not needed when professed, perpetual vows
-- before Diaconate for a religious) are computed by the procedure; ChecksPassed and ChecksCheckedAt keep the last result.

IF OBJECT_ID(N'Seminary.Petition', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Petition
    (
        Id                       int            IDENTITY (1, 1) NOT NULL,
        SeminaryId               int            NOT NULL,
        SeminarianId             int            NOT NULL,
        Milestone                tinyint        NOT NULL,
        PetitionDate             date           NOT NULL,
        PetitionLetter           nvarchar(max)  NULL,
        LetterDocumentId         int            NULL,
        DeclarationOfFreedomOn   date           NULL,
        RetreatDate              date           NULL,
        RetreatPlace             nvarchar(200)  NULL,
        ChecksPassed             bit            NULL,
        ChecksCheckedAt          datetime2(3)   NULL,
        Status                   tinyint        NOT NULL CONSTRAINT DF_Petition_Status DEFAULT (1),
        AdminRecommendation      tinyint        NULL,
        RecommendationNote       nvarchar(1000) NULL,
        RecommendedBy            int            NULL,
        RecommendedAt            datetime2(3)   NULL,
        SentToSponsorAt          datetime2(3)   NULL,
        SponsorAuthorityName     nvarchar(150)  NULL,
        SponsorAuthorityOffice   tinyint        NULL,
        DecisionDate             date           NULL,
        DecisionNote             nvarchar(1000) NULL,
        DimissorialIssuedBy      nvarchar(150)  NULL,
        DimissorialDate          date           NULL,
        DimissorialDocumentId    int            NULL,
        CeremonyDate             date           NULL,
        CeremonyPlace            nvarchar(200)  NULL,
        OrdainingBishopName      nvarchar(150)  NULL,
        OrdainingBishopSee       nvarchar(150)  NULL,
        CertificateDocumentId    int            NULL,
        CreatedBy                int            NULL,
        CreatedAt                datetime2(3)   NOT NULL CONSTRAINT DF_Petition_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy                int            NULL,
        UpdatedAt                datetime2(3)   NULL,
        CONSTRAINT PK_Petition PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Petition_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Petition_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_Petition_LetterDocument FOREIGN KEY (LetterDocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT FK_Petition_DimissorialDocument FOREIGN KEY (DimissorialDocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT FK_Petition_CertificateDocument FOREIGN KEY (CertificateDocumentId) REFERENCES Seminary.Document (Id),
        CONSTRAINT CK_Petition_Milestone CHECK (Milestone BETWEEN 1 AND 5),
        CONSTRAINT CK_Petition_Status CHECK (Status BETWEEN 1 AND 7),
        CONSTRAINT CK_Petition_Recommendation CHECK (AdminRecommendation IS NULL OR AdminRecommendation IN (1, 2)),
        CONSTRAINT CK_Petition_Office CHECK (SponsorAuthorityOffice IS NULL OR SponsorAuthorityOffice IN (1, 2)),
        CONSTRAINT CK_Petition_Sent CHECK (Status < 3 OR (AdminRecommendation IS NOT NULL AND SentToSponsorAt IS NOT NULL)),
        CONSTRAINT CK_Petition_Decision CHECK (Status NOT IN (4, 5, 6, 7) OR (DecisionDate IS NOT NULL AND SponsorAuthorityName IS NOT NULL)),
        CONSTRAINT CK_Petition_Ceremony CHECK (Status <> 7 OR CeremonyDate IS NOT NULL),
        CONSTRAINT CK_Petition_OrdainingBishop CHECK (Status <> 7 OR Milestone NOT IN (4, 5) OR OrdainingBishopName IS NOT NULL)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Petition') AND name = N'UX_Petition_Active')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Petition_Active ON Seminary.Petition (SeminarianId, Milestone) WHERE Status IN (1, 2, 3, 4, 7);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Petition') AND name = N'IX_Petition_List')
    CREATE NONCLUSTERED INDEX IX_Petition_List ON Seminary.Petition (SeminaryId, Status, PetitionDate DESC, Id DESC) INCLUDE (SeminarianId, Milestone, CeremonyDate);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Petition') AND name = N'IX_Petition_Seminarian')
    CREATE NONCLUSTERED INDEX IX_Petition_Seminarian ON Seminary.Petition (SeminarianId, Milestone, Id DESC) INCLUDE (Status, CeremonyDate, DecisionDate);
GO

IF OBJECT_ID(N'Seminary.PetitionVote', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.PetitionVote
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        PetitionId int            NOT NULL,
        StaffId    int            NOT NULL,
        Vote       tinyint        NOT NULL,
        Comment    nvarchar(2000) NULL,
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_PetitionVote_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int            NULL,
        UpdatedAt  datetime2(3)   NULL,
        CONSTRAINT PK_PetitionVote PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PetitionVote_Petition FOREIGN KEY (PetitionId) REFERENCES Seminary.Petition (Id),
        CONSTRAINT FK_PetitionVote_Staff FOREIGN KEY (StaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT CK_PetitionVote_Vote CHECK (Vote BETWEEN 1 AND 3)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.PetitionVote') AND name = N'UX_PetitionVote_Staff')
    CREATE UNIQUE NONCLUSTERED INDEX UX_PetitionVote_Staff ON Seminary.PetitionVote (PetitionId, StaffId) INCLUDE (Vote);
GO
