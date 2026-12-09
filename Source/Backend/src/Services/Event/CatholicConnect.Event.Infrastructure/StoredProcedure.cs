namespace CatholicConnect.Event.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Event microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Event schema (Event.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Event.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Event.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example EventManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Event operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string EventManage = "Event.usp_Event_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;EventResult&gt;(StoredProcedure.EventManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account (by e-mail or id) with PasswordMatches, its held roles and its menu, three result sets. Parameters: @Email, @UserId, @RoleId, @Password.</summary>
        public const string AuthenticationGetUser = "Event.usp_Authentication_GetUser";

        /// <summary>Replaces the password when the current one is right (encrypted in SQL). Parameters: @UserId, @CurrentPassword, @NewPassword, @UpdatedBy. Returns RowsAffected.</summary>
        public const string AuthenticationChangePassword = "Event.usp_Authentication_ChangePassword";

        /// <summary>Forgot / reset password of an organiser account, selected by @ActionId (1 create a token, 2 reset with the token). Parameters: @ActionId, @Email, @TokenHash, @NewPassword, @ExpiryMinutes, @MaxRequests, @WindowMinutes.</summary>
        public const string PasswordResetManage = "Event.usp_PasswordReset_Manage";

        /// <summary>The failed sign-in counter of an e-mail address, selected by @ActionId (1 check the lock, 2 count a wrong password, 3 clear after a good sign-in). Parameters: @ActionId, @Email, @MaxFailures, @WindowMinutes, @LockMinutes. Returns LockSeconds.</summary>
        public const string SignInThrottleManage = "Event.usp_SignInThrottle_Manage";

        /// <summary>The deny list of signed-out access tokens, selected by @ActionId (1 revoke a token id, 2 check a token id). Parameters: @ActionId, @Jti, @ExpiresAtUtc. Returns Result (1) or IsRevoked.</summary>
        public const string RevokedTokenManage = "Event.usp_RevokedToken_Manage";

        /// <summary>The per-user token cut-off set by a password change, selected by @ActionId (1 set, 2 get). Parameters: @ActionId, @UserId, @ValidFromUtc. Returns Result (1) or ValidFromUtc.</summary>
        public const string TokenCutoffManage = "Event.usp_TokenCutoff_Manage";

        /// <summary>The access of the signed-in user to one feature (0 Deny, 1 Read/Write, 2 Read Only). Parameters: @ParishId, @UserId, @RoleId, @FeatureId.</summary>
        public const string ModuleRightGetAccess = "Event.usp_ModuleRight_GetAccess";

        /// <summary>Role rights operations selected by @ActionId (1 list of the editable roles, 2 the effective page rights of a role, 3 save the page rights of a role). Parameters: @ActionId, @ParishId, @RoleId, @Rights.</summary>
        public const string RoleRightManage = "Event.usp_RoleRight_Manage";

        /// <summary>Role operations selected by @ActionId (1 insert, 2 update the name, 3 delete, 4 get by id, 5 list, 6 options). Parameters: @ActionId, @ParishId, @UserId, @Id, @RoleName, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string RoleManage = "Event.usp_Role_Manage";

        /// <summary>Support data operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list of a node, 6 countries, 7 states). Parameters: @ActionId, @ParishId, @NodeId, @Id, @Name, @CountryId, @CreatedBy, @UpdatedBy, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string SupportDataManage = "Event.usp_SupportData_Manage";

        /// <summary>Event operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 set status, 7 update greetings, 8 coordinators, 9 form options). Parameters: @ActionId, @ParishId, @UserId, @Id, the event fields, @Tab, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string EventManage = "Event.usp_Event_Manage";

        /// <summary>Copies an event with its setup into a new Planned event (one result row: the new id, 0 not found, -2 no Planned status). Parameters: @ParishId, @UserId, @Id.</summary>
        public const string EventCopy = "Event.usp_Event_Copy";

        /// <summary>Event image and logo operations selected by @ActionId (1 add image, 2 delete image, 3 get image file name, 4 set logo, 5 get logo file name). Parameters: @ActionId, @ParishId, @UserId, @EventId, @ImageId, @FileName.</summary>
        public const string EventImageManage = "Event.usp_EventImage_Manage";

        /// <summary>Event setting operations selected by @ActionId (1 get, 2 update). Parameters: @ActionId, @ParishId, @UserId, @EventId and the nine module switches.</summary>
        public const string EventSettingManage = "Event.usp_EventSetting_Manage";

        /// <summary>Organization profile operations selected by @ActionId (1 get, 2 save, 3 options). Parameters: @ActionId, @ParishId, @UserId, the profile fields, @CountryId.</summary>
        public const string OrganizationProfileManage = "Event.usp_OrganizationProfile_Manage";

        /// <summary>Speaker operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with the event header, 6 existing users, 7 set logo, 8 get logo file name). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @SpeakerUserId, @FirstName, @LastName, @Email, @JobTitle, @Organization, @Profile, @FileName, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string SpeakerManage = "Event.usp_Speaker_Manage";

        /// <summary>Sponsor operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with the event header, 6 set logo, 7 get logo file name). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Name, @SponsorshipType, @DonationType, @Amount, @ItemName, @ItemCount, @FileName, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string SponsorManage = "Event.usp_Sponsor_Manage";

        /// <summary>Photo gallery operations selected by @ActionId (1 add a photo, 2 delete a photo, 3 get the file name of a photo, 4 list with the event header). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @FileName, @PageNumber, @PageSize, @SortBy, @SortDescending.</summary>
        public const string EventPhotoManage = "Event.usp_EventPhoto_Manage";

        /// <summary>Ticket operations selected by @ActionId (1 insert, 2 update, 3 delete with its discounts, 4 get by id, 5 list with the event header, 6 ticket types). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @TicketTypeId, @IsPaid, @Price, @Quantity, @Description, @SalesStartLocal, @SalesEndLocal, @MinPerOrder, @MaxPerOrder, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string TicketManage = "Event.usp_Ticket_Manage";

        /// <summary>Discount operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 list with the event header, 6 ticket options, 7 price preview). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @TicketId, @Code, @OfferType, @BuyQuantity, @GetQuantity, @Value, @AppliesTo, @TicketNumbers, @ValidFrom, @ValidTo, @UsageLimit, @Quantity, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string DiscountManage = "Event.usp_Discount_Manage";

        /// <summary>Registration settings operations selected by @ActionId (1 get, 2 save). Parameters: @ActionId, @ParishId, @UserId, @EventId, @IsRegistrationEnabled, @StartDate, @EndDate, @MaxRegistrations.</summary>
        public const string RegistrationSettingManage = "Event.usp_RegistrationSetting_Manage";

        /// <summary>Registration form operations selected by @ActionId (1 get with the questions, 2 save the form, 3 delete a question). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Title, @Description, @Questions.</summary>
        public const string RegistrationFormManage = "Event.usp_RegistrationForm_Manage";

        /// <summary>Invitation operations selected by @ActionId (1 insert with the recipients, 2 mark sent, 3 list of the recipients with the event header, 4 share header). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Subject, @Message, @Recipients, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string InvitationManage = "Event.usp_Invitation_Manage";

        /// <summary>Anonymous reads of the public portal selected by @ActionId (1 find events, 2 event page, 3 tickets with offers, 4 price preview, 5 registration form, 6 file name of a public image). Parameters: @ActionId, @EventId, @TicketId, @Quantity, @Kind, @FileId, @PageNumber, @PageSize, @Search.</summary>
        public const string PublicEventManage = "Event.usp_PublicEvent_Manage";

        /// <summary>Participant accounts selected by @ActionId (1 sign up, 2 sign-in read, 3 profile, 4 change password, 5 save a code, 6 verify a code). Parameters: @ActionId, @ParticipantId, @Email, @Password, @NewPassword, @FirstName, @MiddleName, @LastName, @DateOfBirth, @Gender, @Phone, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Code, @CodeMinutes, @MaxAttempts.</summary>
        public const string ParticipantManage = "Event.usp_Participant_Manage";

        /// <summary>Participant notifications selected by @ActionId (1 list, 2 summary, 3 mark read). Parameters: @ActionId, @ParticipantId, @NotificationId, @PageNumber, @PageSize.</summary>
        public const string ParticipantNotificationManage = "Event.usp_ParticipantNotification_Manage";

        /// <summary>Bookings selected by @ActionId (1 create, 2 my bookings, 3 my booking, 4 update attendees, 5 orders of an event). Parameters: @ActionId, @ParticipantId, @ParishId, @EventId, @BookingId, @Items, @Attendees, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string BookingManage = "Event.usp_Booking_Manage";

        /// <summary>Cancels a booking of an event of the parish (staff, Orders page). Parameters: @ParishId, @BookingId. Answers one row, Result: 1 done, 0 not found, -6 completed event, -21 already cancelled.</summary>
        public const string BookingCancel = "Event.usp_Booking_Cancel";

        /// <summary>Online payment of a booking selected by @ActionId (1 start, 2 complete). Parameters: @ActionId, @ParticipantId, @BookingId, @PaymentId, @ProviderReference, @ResultCode, @ResultDetails, @Amount.</summary>
        public const string PaymentManage = "Event.usp_Payment_Manage";

        /// <summary>The MattMoney keys of an organisation (shared with the Donor service), selected by @ActionId (1 read the decrypted keys). Parameters: @ActionId, @OrganizationId, @EncryptionKey.</summary>
        public const string OrganizationPaymentManage = "dbo.usp_OrganizationPayment_Manage";

        /// <summary>Attendee operations selected by @ActionId (1 list with the event header, 2 by id with the form, 3 add, 4 update, 5 delete, 6 import, 7 check in, 8 undo check-in, 9 import template). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @TicketId, @FirstName, @LastName, @Email, @Code, @Answers, @Rows, @IsPaid, @CheckedIn, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string AttendeeManage = "Event.usp_Attendee_Manage";

        /// <summary>The questions of an event and the answers of the attendees of one page of its attendee list (script 134). Parameters: @ParishId, @EventId, @AttendeeIds (a comma separated list of attendee ids).</summary>
        public const string AttendeeAnswerList = "Event.usp_AttendeeAnswer_List";

        /// <summary>Badge operations selected by @ActionId (1 people, 2 templates, 3 template by id, 4 add a template, 5 delete a template, 6 print data, 7 background file). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Title, @BodyText, @TextColor, @FontSize, @Alignment, @FileName, @Role, @Keys, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string BadgeManage = "Event.usp_Badge_Manage";

        /// <summary>Budget and expense operations selected by @ActionId (1 insert budget, 2 update budget, 3 delete budgets, 4 budget by id, 5 list, 6 insert expense, 7 update expense, 8 delete expense, 9 expense by id, 10 expenses of a budget, 11 set attachment, 12 attachment of an expense). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @BudgetId, @Name, @CategoryId, @EstimatedAmount, @FundAllotted, @Notes, @Amount, @Status, @PaymentDate, @Ids, @FileName, @AttachmentName, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string BudgetManage = "Event.usp_Budget_Manage";

        /// <summary>Checklist operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 by id, 5 list, 6 set completed, 7 set important, 8 save order). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Title, @DueDate, @CategoryId, @AssignedUserId, @IsCompleted, @IsImportant, @Ids.</summary>
        public const string ChecklistManage = "Event.usp_Checklist_Manage";

        /// <summary>The dashboard figures of the parish (one action, no @ActionId): five result sets, the summary row, the revenue per currency, the next events, the income per currency and the most urgent pending tasks. Parameters: @ParishId.</summary>
        public const string DashboardGet = "Event.usp_Dashboard_Get";

        /// <summary>The events of the parish that overlap a window of dates, for the calendar (one action, no @ActionId): one result set. Parameters: @ParishId, @StartDate, @EndDate, @EventTypeId.</summary>
        public const string CalendarGet = "Event.usp_Calendar_Get";

        /// <summary>Contact directory operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 by id, 5 contacts, 6 parish users, 7 contact favourite, 8 user favourite, 9 public list, 10 contacts of an event, 11 replace the contacts of an event). Parameters: @ActionId, @ParishId, @UserId, @Id, @ContactUserId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @IsFavourite, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending, @EventId, @ContactIds.</summary>
        public const string ContactManage = "Event.usp_Contact_Manage";

        /// <summary>Event staff user operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 by id, 5 list, 6 set password). Parameters: @ActionId, @ParishId, @UserId, @Id, @FirstName, @LastName, @Email, @Phone, @Password, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string UserManage = "Event.usp_User_Manage";

        /// <summary>Participants list of an organisation (the participant accounts that booked one of its events) selected by @ActionId (1 list). Parameters: @ActionId, @ParishId, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string ParticipantDirectoryManage = "Event.usp_ParticipantDirectory_Manage";

        /// <summary>Live stream operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 by id, 5 list, 6 streams of a participant's booking). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Title, @Description, @JoinUrl, @MeetingId, @Passcode, @StartsAt, @EndsAt.</summary>
        public const string LiveStreamManage = "Event.usp_LiveStream_Manage";

        /// <summary>Donation operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 by id with the payment types, 5 list with the total). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @Name, @PaymentTypeId, @Amount, @DonationDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string DonationManage = "Event.usp_Donation_Manage";

        /// <summary>Donation pledge operations selected by @ActionId (1 add a pledge from the public event page, 2 organiser list with the total, 3 organiser delete; script 141). Parameters: @ActionId, @ParishId, @EventId, @Id, @FirstName, @LastName, @Email, @Amount, @Message, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending, @CooldownMinutes, @MaxPerHour.</summary>
        public const string DonationPledgeManage = "Event.usp_DonationPledge_Manage";

        /// <summary>In-kind item and donor gift operations selected by @ActionId (1 insert item, 2 update item, 3 delete item, 4 item by id, 5 list, 6 set active, 7 insert gift, 8 update gift, 9 delete gift, 10 gift by id, 11 gifts of an item). Parameters: @ActionId, @ParishId, @UserId, @EventId, @Id, @ItemId, @Name, @RequiredQuantity, @IsActive, @DonorName, @DonorRole, @Quantity, @GiftDate, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string InKindItemManage = "Event.usp_InKindItem_Manage";

        /// <summary>The survey engine common to the Event and Donor services (schema dbo), selected by @ActionId (1 insert survey, 2 update survey, 3 delete, 4 by id, 5 list, 6 set status, 7 set image, 8 save response, 9 respondent form, 10 results, 11 text answers, 12 respondents, 13 evaluations, 14 image file name). Parameters: @ActionId, @ParishId, @UserId, @Id, @EventId, @Audience, @Title, @Status, @Questions, @FileName, @EventScope, @QuestionId, @RespondentType, @RespondentId, @RespondentName, @RespondentEmail, @Answers, @PageNumber, @PageSize, @Search, @SortBy, @SortDescending.</summary>
        public const string SurveyManage = "dbo.usp_Survey_Manage";

        /// <summary>Event side of the surveys selected by @ActionId (1 share with attendees, 2 participant surveys of a booking, 3 participant form, 4 participant answers, 5 participant image). Parameters: @ActionId, @ParishId, @UserId, @Id, @EventId, @BookingId, @Ids, @Subject, @Message, @Answers.</summary>
        public const string EventSurveyManage = "Event.usp_EventSurvey_Manage";
    }
}
