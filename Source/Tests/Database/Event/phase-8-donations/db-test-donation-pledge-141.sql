-- Hand test of 141_Event_DonationPledge_LegacyED.sql (Event.DonationPledge, Event.usp_DonationPledge_Manage, the IsFundRaising / DonationEnabled columns of
-- Event.usp_PublicEvent_Manage ActionId 2). Run against optionccom_ed with sqlcmd -C -I -b -d optionccom_ed.
-- The procedure opens and rolls back its own transaction (as Event.usp_Donation_Manage does), so this test cannot run inside an outer transaction and cannot capture the
-- result with INSERT ... EXEC. It therefore changes real rows for a moment and puts them back at the end: it flips IsFundRaising and the Donation switch of one public event
-- (the first event with registration enabled that is not deleted and not Completed), adds pledges with the e-mail domain @example.invalid, and at the end deletes them and
-- restores the fund-raising flag, the target amount and the switch. Each EXEC prints its result; the line before it says what is expected. Needs such an event; prints SKIP otherwise.
SET NOCOUNT ON;

DECLARE @EventId int, @OrgId int, @OtherOrgId int, @WasFundRaising bit, @WasTarget decimal(18, 2), @HadSetting bit, @WasDonationOn bit, @PledgeId int;
SELECT TOP (1) @EventId = e.Id, @OrgId = e.OrgId, @WasFundRaising = e.IsFundRaising, @WasTarget = e.TargetAmount
FROM dbo.Event AS e
INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
WHERE e.IsDeleted = 0 AND Event.fn_EventIsCompleted(e.Id) = 0
ORDER BY e.Id;

IF @EventId IS NULL
BEGIN
    PRINT 'SKIP: no public event that is not Completed';
    RETURN;
END

SET @OtherOrgId = @OrgId + 1;
SELECT @HadSetting = 1, @WasDonationOn = DonationEnabled FROM Event.EventSetting WHERE EventId = @EventId;
SET @HadSetting = ISNULL(@HadSetting, 0);
DELETE FROM Event.DonationPledge WHERE EventId = @EventId AND Email LIKE N'%@example.invalid';

BEGIN TRY
    PRINT 'P1 expect -11 (not a fund-raising event)';
    UPDATE dbo.Event SET IsFundRaising = 0, TargetAmount = NULL WHERE Id = @EventId;
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N'Ann', @LastName = N'Test', @Email = N'Ann.Test@example.invalid', @Amount = 25;

    PRINT 'P2 expect a new id > 0 (pledge added; name trimmed, e-mail lower case, blank message stored as NULL)';
    UPDATE dbo.Event SET IsFundRaising = 1, TargetAmount = 1000 WHERE Id = @EventId;
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N' Ann ', @LastName = N'Test', @Email = N' Ann.Test@example.invalid ', @Amount = 25, @Message = N'  ';
    SELECT Id, FirstName, LastName, Email, Amount, Message FROM Event.DonationPledge WHERE EventId = @EventId AND Email = N'ann.test@example.invalid';

    PRINT 'P3 expect -12 (the same e-mail again within the cooldown)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N'Ann', @LastName = N'Test', @Email = N'ANN.TEST@example.invalid', @Amount = 30;

    PRINT 'P4 expect a new id > 0 (another e-mail)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N'Bob', @LastName = N'Test', @Email = N'bob@example.invalid', @Amount = 50, @Message = N'God bless';

    PRINT 'P5 expect -13 (the hourly cap of the event, here 2)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N'Cy', @LastName = N'Test', @Email = N'cy@example.invalid', @Amount = 10, @MaxPerHour = 2;

    PRINT 'P6 expect 0 (unknown event)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = 2147483000, @FirstName = N'Dee', @LastName = N'Test', @Email = N'dee@example.invalid', @Amount = 10;

    PRINT 'P7 expect -9 (the Donation module is switched off)';
    IF @HadSetting = 1
        UPDATE Event.EventSetting SET DonationEnabled = 0 WHERE EventId = @EventId;
    ELSE
        INSERT INTO Event.EventSetting (EventId, DonationEnabled) VALUES (@EventId, 0);
    EXEC Event.usp_DonationPledge_Manage @ActionId = 1, @EventId = @EventId, @FirstName = N'Eve', @LastName = N'Test', @Email = N'eve@example.invalid', @Amount = 10;
    IF @HadSetting = 1
        UPDATE Event.EventSetting SET DonationEnabled = @WasDonationOn WHERE EventId = @EventId;
    ELSE
        DELETE FROM Event.EventSetting WHERE EventId = @EventId;

    PRINT 'P8 expect one header row with TotalAmount 75.00 (25 + 50), then 2 pledges, then TotalCount 2';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 2, @ParishId = @OrgId, @EventId = @EventId, @PageNumber = 1, @PageSize = 10;

    PRINT 'P9 expect NO header row and no pledge rows (another organisation)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 2, @ParishId = @OtherOrgId, @EventId = @EventId, @PageNumber = 1, @PageSize = 10;

    PRINT 'P10 expect IsFundRaising 1 and DonationEnabled 1 as the last two columns of the public event page';
    EXEC Event.usp_PublicEvent_Manage @ActionId = 2, @EventId = @EventId;

    SELECT TOP (1) @PledgeId = Id FROM Event.DonationPledge WHERE EventId = @EventId AND Email LIKE N'%@example.invalid' ORDER BY Id;

    PRINT 'P11 expect 0 (delete by another organisation)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 3, @ParishId = @OtherOrgId, @EventId = @EventId, @Id = @PledgeId;

    PRINT 'P12 expect 1 (delete by the organiser)';
    EXEC Event.usp_DonationPledge_Manage @ActionId = 3, @ParishId = @OrgId, @EventId = @EventId, @Id = @PledgeId;

    PRINT 'P13 expect error 50001 (unknown action)';
    BEGIN TRY
        EXEC Event.usp_DonationPledge_Manage @ActionId = 99;
    END TRY
    BEGIN CATCH
        PRINT 'error ' + CAST(ERROR_NUMBER() AS varchar(12));
    END CATCH
END TRY
BEGIN CATCH
    PRINT 'TEST ERROR: ' + ERROR_MESSAGE();
END CATCH

-- Clean up: the test pledges are deleted and the flags are put back, whatever happened above.
DELETE FROM Event.DonationPledge WHERE EventId = @EventId AND Email LIKE N'%@example.invalid';
UPDATE dbo.Event SET IsFundRaising = @WasFundRaising, TargetAmount = @WasTarget WHERE Id = @EventId;
IF @HadSetting = 1
    UPDATE Event.EventSetting SET DonationEnabled = @WasDonationOn WHERE EventId = @EventId;
ELSE
    DELETE FROM Event.EventSetting WHERE EventId = @EventId;
PRINT 'Cleaned up: test pledges deleted, IsFundRaising and the Donation switch restored.';
