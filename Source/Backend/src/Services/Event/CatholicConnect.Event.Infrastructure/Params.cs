namespace CatholicConnect.Event.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Event microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Event for EventController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Event.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Event.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Event microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The organisation (dbo.OrganizationPayment.OrganizationId) whose payment keys are read.</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>The passphrase the OrgKeys are encrypted with (MattMoney:OrgKeyEncryptionKey, nvarchar(128)).</summary>
            public const string EncryptionKey = "@EncryptionKey";

            /// <summary>The ISO 4217 currency code (three letters) of an event or of an organization.</summary>
            public const string CurrencyCode = "@CurrencyCode";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The signed-in user's parish (UserContextData.ParishId); every query of this service is limited to it.</summary>
            public const string ParishId = "@ParishId";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>An e-mail address (the sign-in look-up).</summary>
            public const string Email = "@Email";

            /// <summary>A role (dbo.Role.Id): the role of the caller, or the role a session works with.</summary>
            public const string RoleId = "@RoleId";
            /// <summary>The signed-in user (UserContextData.UserId): the account of a sign-in look-up, or the user who changes a row of an event feature.</summary>
            public const string UserId = "@UserId";

            /// <summary>The row identifier (a support data row, or an event).</summary>
            public const string Id = "@Id";

            /// <summary>The name of a row (a support data row, or an event).</summary>
            public const string Name = "@Name";

            /// <summary>The country (the states of a country, or the country of the organization profile), or NULL for all.</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The event a file, a setting, a speaker, a sponsor or a photo belongs to (Event.EventImage, Event.EventSetting, Event.Speaker, Event.Sponsor, Event.EventPhoto).</summary>
            public const string EventId = "@EventId";

            /// <summary>The event type (support data node 3) of an event (EventController), or the type the calendar is limited to (DashboardController), or NULL.</summary>
            public const string EventTypeId = "@EventTypeId";

            /// <summary>The first day of a period: the registration period (RegistrationController) or the calendar window (DashboardController), or NULL.</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The last day of a period: the registration period (RegistrationController) or the calendar window (DashboardController), or NULL.</summary>
            public const string EndDate = "@EndDate";

            /// <summary>A server-chosen file name: an image, a logo (event organizer, speaker, sponsor) or a gallery photo, or NULL to clear a logo.</summary>
            public const string FileName = "@FileName";

            /// <summary>Paid (1) or free (0): the ticket being saved (TicketController), or the paid / free filter of the attendee list, NULL for both (AttendeeController, CheckInController).</summary>
            public const string IsPaid = "@IsPaid";

            /// <summary>A title: of the registration form, or NULL (RegistrationController), or of a badge template (BadgeController).</summary>
            public const string Title = "@Title";

            /// <summary>A description: of an event, of a ticket, or of the registration form of an event (moved from Params.Event in phase 4).</summary>
            public const string Description = "@Description";

            /// <summary>A number of tickets: the available quantity of a ticket (0 = unlimited), or the quantity of an order in the price preview.</summary>
            public const string Quantity = "@Quantity";

            /// <summary>A ticket of an event (Event.Ticket.Id): the ticket of a discount, or of a price preview (moved from Params.Discount in phase 5).</summary>
            public const string TicketId = "@TicketId";

            /// <summary>A code: a discount code, or an e-mail verification code of a participant (moved from Params.Discount in phase 5).</summary>
            public const string Code = "@Code";

            /// <summary>A first name: of a speaker or of a participant (moved from Params.Speaker in phase 5).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>A last name: of a speaker or of a participant (moved from Params.Speaker in phase 5).</summary>
            public const string LastName = "@LastName";

            /// <summary>A password as typed on the sign-in form; the procedure compares it and never returns it.</summary>
            public const string Password = "@Password";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The first address line.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>The second address line.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city.</summary>
            public const string City = "@City";

            /// <summary>The state, or NULL for a country without states.</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The phone number.</summary>
            public const string Phone = "@Phone";

            /// <summary>The participant of the public portal (Event.Participant.Id), always the one of the participant token.</summary>
            public const string ParticipantId = "@ParticipantId";

            /// <summary>A category: of the event (support data node 2), of a budget or a contact (node 2), or of a checklist task (node 7).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>An amount of money: a sponsor's donation (donation type 1), or an expense of a budget.</summary>
            public const string Amount = "@Amount";

            /// <summary>A job title: of a speaker, or of a contact of the directory.</summary>
            public const string JobTitle = "@JobTitle";

            /// <summary>Notes of a budget or of a contact, or NULL.</summary>
            public const string Notes = "@Notes";

            /// <summary>A JSON array of identifiers: the budgets to delete, or the pending checklist tasks in their new order.</summary>
            public const string Ids = "@Ids";

            /// <summary>The status of an expense (1 Pending, 2 Paid) or of a survey (1 Draft, 2 Published, 3 Closed) (moved from Params.Budget in phase 9).</summary>
            public const string Status = "@Status";

            /// <summary>The questions as a JSON array: of the registration form (Id, Label, InputType, Options, IsRequired) or of a survey (Id, Text, QuestionType, IsRequired, Options), in the order shown (moved from Params.Registration in phase 9).</summary>
            public const string Questions = "@Questions";

            /// <summary>The subject of an invitation or of a survey share (moved from Params.Invitation in phase 9).</summary>
            public const string Subject = "@Subject";

            /// <summary>The message of an invitation (or NULL) or of a survey share (moved from Params.Invitation in phase 9).</summary>
            public const string Message = "@Message";

            /// <summary>The answers as a JSON array: of one attendee (QuestionId, Answer) or of a survey response (QuestionId, OptionIds, AnswerText) (moved from Params.Attendee in phase 9).</summary>
            public const string Answers = "@Answers";

            /// <summary>The booking (Event.Booking.Id): of the participant bookings and of the participant surveys (moved from Params.ParticipantBooking in phase 9).</summary>
            public const string BookingId = "@BookingId";

            /// <summary>The audience of a survey: 1 Participants, 2 Donors, 3 Staff evaluation (the surveys and the evaluations).</summary>
            public const string Audience = "@Audience";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures that no other controller uses; UserId is also the key of the access check.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The feature whose access is checked (Event.ModuleFeature.Id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The jti claim of an access token (Event.usp_RevokedToken_Manage).</summary>
            public const string Jti = "@Jti";

            /// <summary>When an access token expires, UTC (Event.usp_RevokedToken_Manage).</summary>
            public const string ExpiresAtUtc = "@ExpiresAtUtc";

            /// <summary>The time from which the tokens of a user are valid, UTC (Event.usp_TokenCutoff_Manage).</summary>
            public const string ValidFromUtc = "@ValidFromUtc";

            /// <summary>The new password of a password reset.</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The SHA-256 of a reset token as lower-case hexadecimal (char(64)).</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>Minutes a reset token stays valid (PasswordResetLimits.ExpiryMinutes).</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most reset requests in the window (PasswordResetLimits.MaxRequests).</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The most wrong passwords an e-mail address may type in the window before it is locked (AuthenticationLimits.SignInMaxFailures).</summary>
            public const string MaxFailures = "@MaxFailures";

            /// <summary>The minutes an e-mail address stays locked after too many wrong passwords (AuthenticationLimits.SignInLockMinutes).</summary>
            public const string LockMinutes = "@LockMinutes";

            /// <summary>The window of the reset rate limit and of the failed sign-in count in minutes (PasswordResetLimits.WindowMinutes, AuthenticationLimits.SignInWindowMinutes).</summary>
            public const string WindowMinutes = "@WindowMinutes";
        }

        /// <summary>
        /// Parameters of the SupportDataController procedure (Event.usp_SupportData_Manage) that no other controller uses.
        /// </summary>
        public static class SupportData
        {
            /// <summary>The list the row belongs to: 1 Location to 8 Ticket Type (SupportDataNode).</summary>
            public const string NodeId = "@NodeId";

            /// <summary>The signed-in user who adds a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";
        }

        /// <summary>
        /// Parameters of the EventController procedures that no other controller uses; constants are added per feature.
        /// </summary>
        public static class Event
        {
            /// <summary>The mode of the event: 0 Offline, 1 Online.</summary>
            public const string ModeOfEvent = "@ModeOfEvent";

            /// <summary>The number of participants.</summary>
            public const string NumberOfParticipants = "@NumberOfParticipants";

            /// <summary>The local start (date and time in the zone of the event); the procedure converts it to UTC.</summary>
            public const string StartsAtLocal = "@StartsAtLocal";

            /// <summary>The local end (date and time in the zone of the event); the procedure converts it to UTC.</summary>
            public const string EndsAtLocal = "@EndsAtLocal";

            /// <summary>The time zone of the event (a name of sys.time_zone_info).</summary>
            public const string TimeZoneId = "@TimeZoneId";

            /// <summary>The location (support data node 1).</summary>
            public const string LocationId = "@LocationId";

            /// <summary>The status (support data node 4).</summary>
            public const string StatusId = "@StatusId";

            /// <summary>The coordinator, an active user of the parish.</summary>
            public const string CoordinatorUserId = "@CoordinatorUserId";

            /// <summary>The tags text, or NULL.</summary>
            public const string Tags = "@Tags";

            /// <summary>The meeting link of an online event.</summary>
            public const string MeetingLink = "@MeetingLink";

            /// <summary>Whether the event is a fund-raising event.</summary>
            public const string IsFundRaising = "@IsFundRaising";

            /// <summary>The fund-raising target, or NULL.</summary>
            public const string TargetAmount = "@TargetAmount";

            /// <summary>Whether the event is shared globally.</summary>
            public const string IsGlobalShare = "@IsGlobalShare";

            /// <summary>The first greeting text, or NULL.</summary>
            public const string Greeting1 = "@Greeting1";

            /// <summary>The second greeting text, or NULL.</summary>
            public const string Greeting2 = "@Greeting2";

            /// <summary>The list tab: 0 All, 1 Ongoing, 2 Upcoming, 3 Past.</summary>
            public const string Tab = "@Tab";
        }

        /// <summary>
        /// Parameters of the EventFileController procedure (Event.usp_EventImage_Manage) that no other controller uses.
        /// </summary>
        public static class EventFile
        {
            /// <summary>The image identifier (Event.EventImage.Id).</summary>
            public const string ImageId = "@ImageId";
        }

        /// <summary>
        /// Parameters of the EventSettingController procedure (Event.usp_EventSetting_Manage) that no other controller uses (the nine module switches).
        /// </summary>
        public static class EventSetting
        {
            /// <summary>The Checklist switch.</summary>
            public const string ChecklistEnabled = "@ChecklistEnabled";

            /// <summary>The Budget switch.</summary>
            public const string BudgetEnabled = "@BudgetEnabled";

            /// <summary>The Donation switch.</summary>
            public const string DonationEnabled = "@DonationEnabled";

            /// <summary>The In-Kind Gifts switch.</summary>
            public const string InKindGiftsEnabled = "@InKindGiftsEnabled";

            /// <summary>The Registration Form (ticketing) switch.</summary>
            public const string RegistrationFormEnabled = "@RegistrationFormEnabled";

            /// <summary>The Discounts switch.</summary>
            public const string DiscountsEnabled = "@DiscountsEnabled";

            /// <summary>The Sponsors switch.</summary>
            public const string SponsorsEnabled = "@SponsorsEnabled";

            /// <summary>The Speakers switch.</summary>
            public const string SpeakersEnabled = "@SpeakersEnabled";

            /// <summary>The Photo Gallery switch.</summary>
            public const string PhotoGalleryEnabled = "@PhotoGalleryEnabled";
        }

        /// <summary>
        /// Parameters of the DashboardController procedure (Event.usp_Dashboard_Get) that no other controller uses; the parish is Params.Common.ParishId.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>The year of the month filter.</summary>
            public const string Year = "@Year";

            /// <summary>The month of the month filter.</summary>
            public const string Month = "@Month";
        }

        /// <summary>
        /// Parameters of the OrganizationProfileController procedure (Event.usp_OrganizationProfile_Manage) that no other controller uses.
        /// </summary>
        public static class OrganizationProfile
        {
            /// <summary>The organization name.</summary>
            public const string OrganizationName = "@OrganizationName";

            /// <summary>The web address.</summary>
            public const string WebAddress = "@WebAddress";

            /// <summary>The Twitter link.</summary>
            public const string Twitter = "@Twitter";

            /// <summary>The Facebook link.</summary>
            public const string Facebook = "@Facebook";

            /// <summary>The industry identifier.</summary>
            public const string IndustryId = "@IndustryId";

            /// <summary>The business type identifier.</summary>
            public const string BusinessTypeId = "@BusinessTypeId";
        }

        /// <summary>
        /// Parameters of the SpeakerController procedure (Event.usp_Speaker_Manage) that no other controller uses; the e-mail is Params.Common.Email.
        /// </summary>
        public static class Speaker
        {
            /// <summary>The parish user the speaker is (an "existing user" speaker), or NULL for a speaker typed on the form.</summary>
            public const string SpeakerUserId = "@SpeakerUserId";

            /// <summary>The organization, or NULL.</summary>
            public const string Organization = "@Organization";

            /// <summary>The profile text, or NULL.</summary>
            public const string Profile = "@Profile";
        }

        /// <summary>
        /// Parameters of the SponsorController procedure (Event.usp_Sponsor_Manage) that no other controller uses; the name is Params.Common.Name.
        /// </summary>
        public static class Sponsor
        {
            /// <summary>The type of sponsorship: 1 Title Sponsor, 2 Associate Sponsor.</summary>
            public const string SponsorshipType = "@SponsorshipType";

            /// <summary>The type of donation: 1 Amount, 2 In Kind Gifts.</summary>
            public const string DonationType = "@DonationType";

            /// <summary>The donated item (donation type 2), or NULL.</summary>
            public const string ItemName = "@ItemName";

            /// <summary>The number of donated items (donation type 2), or NULL.</summary>
            public const string ItemCount = "@ItemCount";
        }

        /// <summary>
        /// Parameters of the UserController procedure (Event.usp_User_Manage) that no other controller uses: none, its parameters (ActionId, ParishId, UserId, Id, FirstName,
        /// LastName, Email, Phone, RoleId, Password and the paging values) are all in Params.Common.
        /// </summary>
        public static class User
        {
        }

        /// <summary>
        /// Parameters of the RoleController procedure (Event.usp_Role_Manage) that no other controller uses; the others (ActionId, ParishId, UserId, Id and the paging values) are in Params.Common.
        /// </summary>
        public static class Role
        {
            /// <summary>The name of the role.</summary>
            public const string RoleName = "@RoleName";
        }

        /// <summary>
        /// Parameters of the PhotoGalleryController procedure (Event.usp_EventPhoto_Manage) that no other controller uses: none, its parameters (ActionId, ParishId,
        /// UserId, EventId, Id, FileName and the paging values) are all in Params.Common.
        /// </summary>
        public static class PhotoGallery
        {
        }

        /// <summary>
        /// Parameters of the TicketController procedure (Event.usp_Ticket_Manage) that no other controller uses; the description and the quantity are in Params.Common.
        /// </summary>
        public static class Ticket
        {
            /// <summary>The ticket name (the procedure finds or creates the Event.SupportData node 8 row of the parish that carries it).</summary>
            public const string TicketName = "@TicketName";

            /// <summary>The price of a paid ticket (0 for a free ticket).</summary>
            public const string Price = "@Price";

            /// <summary>The local start of the sales period (date and time in the zone of the event); the procedure converts it to UTC.</summary>
            public const string SalesStartLocal = "@SalesStartLocal";

            /// <summary>The local end of the sales period (date and time in the zone of the event); the procedure converts it to UTC.</summary>
            public const string SalesEndLocal = "@SalesEndLocal";

            /// <summary>The fewest tickets of one order.</summary>
            public const string MinPerOrder = "@MinPerOrder";

            /// <summary>The most tickets of one order.</summary>
            public const string MaxPerOrder = "@MaxPerOrder";
        }

        /// <summary>
        /// Parameters of the DiscountController procedure (Event.usp_Discount_Manage) that no other controller uses; the quantity of the preview is Params.Common.Quantity.
        /// </summary>
        public static class Discount
        {
            /// <summary>The offer type: 1 Buy X Get Y Free, 2 Reduction, 3 Percentage.</summary>
            public const string OfferType = "@OfferType";

            /// <summary>The tickets to buy of an offer 1 discount, or NULL.</summary>
            public const string BuyQuantity = "@BuyQuantity";

            /// <summary>The free tickets of an offer 1 discount, or NULL.</summary>
            public const string GetQuantity = "@GetQuantity";

            /// <summary>The reduction (offer 2) or the percentage (offer 3), or NULL.</summary>
            public const string Value = "@Value";

            /// <summary>The tickets an offer 2 or 3 discount applies to: 1 all, 2 specific numbers, 3 a range; or NULL.</summary>
            public const string AppliesTo = "@AppliesTo";

            /// <summary>The ticket numbers ("1,2,5") or the range ("1-10"), or NULL.</summary>
            public const string TicketNumbers = "@TicketNumbers";

            /// <summary>The first day the discount is valid, or NULL.</summary>
            public const string ValidFrom = "@ValidFrom";

            /// <summary>The last day the discount is valid, or NULL.</summary>
            public const string ValidTo = "@ValidTo";

            /// <summary>The most tickets the discount applies to, or NULL.</summary>
            public const string UsageLimit = "@UsageLimit";
        }

        /// <summary>
        /// Parameters of the RegistrationController procedures (Event.usp_RegistrationSetting_Manage and Event.usp_RegistrationForm_Manage) that no other controller
        /// uses; the form description is Params.Common.Description.
        /// </summary>
        public static class Registration
        {
            /// <summary>Whether registration is open.</summary>
            public const string IsRegistrationEnabled = "@IsRegistrationEnabled";

            /// <summary>The most registrations (0 = no limit).</summary>
            public const string MaxRegistrations = "@MaxRegistrations";
        }

        /// <summary>
        /// Parameters of the InvitationController procedure (Event.usp_Invitation_Manage) that no other controller uses.
        /// </summary>
        public static class Invitation
        {
            /// <summary>The e-mail addresses, comma separated: the recipients of a new invitation, or those the mail service sent.</summary>
            public const string Recipients = "@Recipients";
        }

        /// <summary>
        /// Parameters of the PublicEventController procedure (Event.usp_PublicEvent_Manage) that no other controller uses.
        /// </summary>
        public static class PublicEvent
        {
            /// <summary>The kind of a public image (PublicFileKind: 1 event image, 2 organizer logo, 3 speaker logo, 4 sponsor logo, 5 photo).</summary>
            public const string Kind = "@Kind";

            /// <summary>The row of the public image (the image, speaker, sponsor or photo identifier).</summary>
            public const string FileId = "@FileId";
        }

        /// <summary>
        /// Parameters of the ParticipantAccountController procedure (Event.usp_Participant_Manage) that no other controller uses.
        /// </summary>
        public static class ParticipantAccount
        {
            /// <summary>The middle name, or NULL.</summary>
            public const string MiddleName = "@MiddleName";

            /// <summary>The date of birth, or NULL.</summary>
            public const string DateOfBirth = "@DateOfBirth";

            /// <summary>The gender (1 Male, 2 Female, 3 Other), or NULL.</summary>
            public const string Gender = "@Gender";

            /// <summary>The minutes a new verification code stays valid.</summary>
            public const string CodeMinutes = "@CodeMinutes";

            /// <summary>The wrong tries a verification code allows.</summary>
            public const string MaxAttempts = "@MaxAttempts";
        }

        /// <summary>
        /// Parameters of the ParticipantBookingController and OrderController procedure (Event.usp_Booking_Manage) that no other controller uses.
        /// </summary>
        public static class ParticipantBooking
        {
            /// <summary>The ticket lines of a new booking: a JSON array of { ticketId, quantity }.</summary>
            public const string Items = "@Items";

            /// <summary>The attendees of a booking with their answers: a JSON array.</summary>
            public const string Attendees = "@Attendees";

            /// <summary>The payment of a booking (Event.BookingPayment.Id).</summary>
            public const string PaymentId = "@PaymentId";

            /// <summary>The reference of the payment at the provider.</summary>
            public const string ProviderReference = "@ProviderReference";

            /// <summary>The result code the provider sent back (0 = paid).</summary>
            public const string ResultCode = "@ResultCode";

            /// <summary>The result text the provider sent back.</summary>
            public const string ResultDetails = "@ResultDetails";

            /// <summary>The amount the provider reports as paid.</summary>
            public const string Amount = "@Amount";
        }

        /// <summary>
        /// Parameters of the ParticipantNotificationController procedure (Event.usp_ParticipantNotification_Manage) that no other controller uses.
        /// </summary>
        public static class ParticipantNotification
        {
            /// <summary>The notification (Event.ParticipantNotification.Id).</summary>
            public const string NotificationId = "@NotificationId";
        }

        /// <summary>
        /// Parameters of the AttendeeController and CheckInController procedure (Event.usp_Attendee_Manage) that no other controller uses; the names, the e-mail, the ticket and the
        /// attendee code (Params.Common.Code) are in Params.Common.
        /// </summary>
        public static class Attendee
        {
            /// <summary>The rows of an import: a JSON array of { Row, TicketId, FirstName, LastName, Email, Answers }.</summary>
            public const string Rows = "@Rows";

            /// <summary>Whether the list is limited to checked-in attendees (1) or not checked in (0), or NULL for both.</summary>
            public const string CheckedIn = "@CheckedIn";

            /// <summary>The attendees of one page of the list: a comma separated list of attendee ids (Event.usp_AttendeeAnswer_List).</summary>
            public const string AttendeeIds = "@AttendeeIds";
        }

        /// <summary>
        /// Parameters of the BadgeController procedure (Event.usp_Badge_Manage) that no other controller uses; the file name is Params.Common.FileName.
        /// </summary>
        public static class Badge
        {
            /// <summary>The text of a badge template.</summary>
            public const string BodyText = "@BodyText";

            /// <summary>The text colour of a badge template (#rrggbb).</summary>
            public const string TextColor = "@TextColor";

            /// <summary>The font size of a badge template in points.</summary>
            public const string FontSize = "@FontSize";

            /// <summary>The alignment of a badge template (1 left, 2 centre, 3 right).</summary>
            public const string Alignment = "@Alignment";

            /// <summary>The role filter of the people list (0 or NULL all, 1 participants, 2 speakers).</summary>
            public const string Role = "@Role";

            /// <summary>The keys of the people to print: a JSON array of A{id} and S{id} texts.</summary>
            public const string Keys = "@Keys";
        }

        /// <summary>
        /// Parameters of the BudgetController procedure (Event.usp_Budget_Manage) that no other controller uses.
        /// </summary>
        public static class Budget
        {
            /// <summary>The budget of an expense (Event.Budget.Id).</summary>
            public const string BudgetId = "@BudgetId";

            /// <summary>The estimated cost of a budget.</summary>
            public const string EstimatedAmount = "@EstimatedAmount";

            /// <summary>The fund allotted to a budget.</summary>
            public const string FundAllotted = "@FundAllotted";

            /// <summary>The payment date of a paid expense, or NULL.</summary>
            public const string PaymentDate = "@PaymentDate";

            /// <summary>The original name of an expense attachment (shown on download), or NULL.</summary>
            public const string AttachmentName = "@AttachmentName";
        }

        /// <summary>
        /// Parameters of the ChecklistController procedure (Event.usp_Checklist_Manage) that no other controller uses.
        /// </summary>
        public static class Checklist
        {
            /// <summary>The due date of a task, or NULL.</summary>
            public const string DueDate = "@DueDate";

            /// <summary>The contact of the event a task is assigned to, or NULL.</summary>
            public const string AssignedContactId = "@AssignedContactId";

            /// <summary>The user of the organization (event staff) a task is assigned to, or NULL.</summary>
            public const string AssignedUserId = "@AssignedUserId";

            /// <summary>Whether a task is completed.</summary>
            public const string IsCompleted = "@IsCompleted";

            /// <summary>Whether a task is marked important.</summary>
            public const string IsImportant = "@IsImportant";

            /// <summary>The status of a task: 0 Not Started, 1 In Progress, 2 On Hold.</summary>
            public const string TaskStatus = "@TaskStatus";
        }

        /// <summary>
        /// Parameters of the ContactController procedure (Event.usp_Contact_Manage) that no other controller uses.
        /// </summary>
        public static class Contact
        {
            /// <summary>The user of the parish whose favourite flag is set (the Parish Users tab).</summary>
            public const string ContactUserId = "@ContactUserId";

            /// <summary>The company or individual name of a contact.</summary>
            public const string Company = "@Company";

            /// <summary>Whether a contact or a user is a favourite.</summary>
            public const string IsFavourite = "@IsFavourite";

            /// <summary>The picked contacts of an event as a comma separated list of ids (ActionId 11).</summary>
            public const string ContactIds = "@ContactIds";
        }

        /// <summary>
        /// Parameters of the LiveStreamController procedure (Event.usp_LiveStream_Manage) that no other controller uses. Named after the feature (Live Streaming)
        /// because a type name may not end in "Stream" (CA1711).
        /// </summary>
        public static class LiveStreaming
        {
            /// <summary>The join link of a live stream (an https address).</summary>
            public const string JoinUrl = "@JoinUrl";

            /// <summary>The meeting id of a live stream, or NULL.</summary>
            public const string MeetingId = "@MeetingId";

            /// <summary>The meeting passcode of a live stream, or NULL.</summary>
            public const string Passcode = "@Passcode";

            /// <summary>The start of a live stream, local to the event's time zone.</summary>
            public const string StartsAt = "@StartsAt";

            /// <summary>The end of a live stream, local to the event's time zone.</summary>
            public const string EndsAt = "@EndsAt";
        }

        /// <summary>
        /// Parameters of the DonationController procedure (Event.usp_Donation_Manage) that no other controller uses.
        /// </summary>
        public static class Donation
        {
            /// <summary>The payment type of a donation (a Payment Type row of the parish's support data).</summary>
            public const string PaymentTypeId = "@PaymentTypeId";

            /// <summary>The date of a donation (a date, in the event's time zone).</summary>
            public const string DonationDate = "@DonationDate";

            /// <summary>The minutes during which the same e-mail address cannot pledge to the same event again (Event.usp_DonationPledge_Manage).</summary>
            public const string CooldownMinutes = "@CooldownMinutes";

            /// <summary>The most pledges one event takes in an hour (Event.usp_DonationPledge_Manage).</summary>
            public const string MaxPerHour = "@MaxPerHour";
        }

        /// <summary>
        /// Parameters of the InKindItemController procedure (Event.usp_InKindItem_Manage) that no other controller uses.
        /// </summary>
        public static class InKindItem
        {
            /// <summary>The in-kind item a gift belongs to or whose gifts are listed.</summary>
            public const string ItemId = "@ItemId";

            /// <summary>The required quantity of an in-kind item (0 = no fixed target).</summary>
            public const string RequiredQuantity = "@RequiredQuantity";

            /// <summary>Whether an in-kind item is active (an inactive item takes no new gift).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The donor name of a gift.</summary>
            public const string DonorName = "@DonorName";

            /// <summary>The role of the donor of a gift, or NULL.</summary>
            public const string DonorRole = "@DonorRole";

            /// <summary>The date of a gift (a date, in the event's time zone).</summary>
            public const string GiftDate = "@GiftDate";
        }

        /// <summary>
        /// Parameters of the SurveyController procedures (dbo.usp_Survey_Manage, Event.usp_EventSurvey_Manage) that no other controller uses.
        /// </summary>
        public static class Survey
        {
            /// <summary>The tab of the survey list: 1 event surveys, 2 default surveys.</summary>
            public const string EventScope = "@EventScope";

            /// <summary>The question whose text answers are listed.</summary>
            public const string QuestionId = "@QuestionId";
        }

        /// <summary>
        /// Parameters of the EvaluationController procedure (dbo.usp_Survey_Manage, the staff evaluation of an event) that no other controller uses.
        /// </summary>
        public static class Evaluation
        {
            /// <summary>The kind of respondent: 1 Participant, 2 Donor, 3 Staff user.</summary>
            public const string RespondentType = "@RespondentType";

            /// <summary>The identifier of the respondent in the table of its kind (the signed-in staff user for an evaluation).</summary>
            public const string RespondentId = "@RespondentId";
        }

        /// <summary>
        /// Parameters of the RoleRightController procedure (Event.usp_RoleRight_Manage) that no other controller uses; the role and the organisation are Params.Common.RoleId and Params.Common.ParishId.
        /// </summary>
        public static class RoleRight
        {
            /// <summary>The page rights to save as a JSON array of { featureId, accessRight }.</summary>
            public const string Rights = "@Rights";
        }
    }
}
