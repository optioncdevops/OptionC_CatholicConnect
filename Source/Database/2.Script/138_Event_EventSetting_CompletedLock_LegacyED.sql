-- Event Settings: a Completed event is locked as a whole (parity review of 2026-11-18, decision of the owner "build the remaining decision items"). The legacy page (EventSettings.cshtml)
-- switched every box and Save off for a Completed event; until now only the Discounts switch was refused. ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 107); the
-- optionccom_parish twin waits for the owner.
-- Event.usp_EventSetting_Manage is re-created from the text of 107 with ONE change in ActionId 2 (update): when the event is Completed the answer is Result -6 and nothing is written,
-- whatever switches are sent. ActionId 1 (get) is unchanged. Safe to run more than once. Run with sqlcmd -I.
GO
CREATE OR ALTER PROCEDURE Event.usp_EventSetting_Manage
    @ActionId                int,
    @ParishId                int = NULL,
    @UserId                  int = NULL,
    @EventId                 int = NULL,
    @ChecklistEnabled        bit = NULL,
    @BudgetEnabled           bit = NULL,
    @DonationEnabled         bit = NULL,
    @InKindGiftsEnabled      bit = NULL,
    @RegistrationFormEnabled bit = NULL,
    @DiscountsEnabled        bit = NULL,
    @SponsorsEnabled         bit = NULL,
    @SpeakersEnabled         bit = NULL,
    @PhotoGalleryEnabled     bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Completed bit;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT e.Id AS EventId, e.Name AS EventName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted, e.IsFundRaising, CAST(e.ModeOfEvent AS int) AS ModeOfEvent,
               ISNULL(s.ChecklistEnabled, 1) AS ChecklistEnabled, ISNULL(s.BudgetEnabled, 1) AS BudgetEnabled, ISNULL(s.DonationEnabled, 1) AS DonationEnabled,
               ISNULL(s.InKindGiftsEnabled, 1) AS InKindGiftsEnabled, ISNULL(s.RegistrationFormEnabled, 1) AS RegistrationFormEnabled,
               ISNULL(s.DiscountsEnabled, 1) AS DiscountsEnabled, ISNULL(s.SponsorsEnabled, 1) AS SponsorsEnabled, ISNULL(s.SpeakersEnabled, 1) AS SpeakersEnabled,
               ISNULL(s.PhotoGalleryEnabled, 1) AS PhotoGalleryEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS s ON s.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Completed = CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
            WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.EventSetting WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId)
                INSERT INTO Event.EventSetting (EventId) VALUES (@EventId);

            -- A Completed event is locked: none of the nine switches can change (the legacy page switched every box and Save off for a Completed event).
            IF @Completed = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.EventSetting
            SET ChecklistEnabled = @ChecklistEnabled, BudgetEnabled = @BudgetEnabled, DonationEnabled = @DonationEnabled, InKindGiftsEnabled = @InKindGiftsEnabled,
                RegistrationFormEnabled = @RegistrationFormEnabled, DiscountsEnabled = @DiscountsEnabled, SponsorsEnabled = @SponsorsEnabled,
                SpeakersEnabled = @SpeakersEnabled, PhotoGalleryEnabled = @PhotoGalleryEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
