namespace CatholicConnect.Donor.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Donor microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Donor for DonorController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Donor.Id. Add a class when a controller is added.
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
    /// parameters.Add(Params.Donor.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Donor microservice: the action selector, the server-side list parameters
        /// (the fields of PagedQueryDTO), and the account, organisation, password and profile parameters that two or more controllers take
        /// (Authentication, Registration, Organization, Donor, Profile, Group, Membership, Subscription).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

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

            /// <summary>The e-mail address of an account or an organisation (varchar(50)).</summary>
            public const string Email = "@Email";

            /// <summary>The password typed by the user (nvarchar(50)); encrypted and compared in SQL Server, never stored as given.</summary>
            public const string Password = "@Password";

            /// <summary>The organisation (dbo.Organizations.OrganizationId).</summary>
            public const string OrgId = "@OrgId";

            /// <summary>The account (dbo.UserDetails.UserId): the signed-in user of the token.</summary>
            public const string UserId = "@UserId";

            /// <summary>The role: 2 Admin, 3 Donor (1 SuperAdmin was retired by script 070).</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The first name of an account (varchar(50)).</summary>
            public const string FirstName = "@FirstName";

            /// <summary>The last name of an account (varchar(50)).</summary>
            public const string LastName = "@LastName";

            /// <summary>The gender: 1 Male, 2 Female, 3 Others, or NULL.</summary>
            public const string Gender = "@Gender";

            /// <summary>The home number, 10 digits (varchar(10)).</summary>
            public const string HomeNumber = "@HomeNumber";

            /// <summary>The work number, 10 digits (varchar(10)).</summary>
            public const string WorkNumber = "@WorkNumber";

            /// <summary>The phone number, 10 digits (varchar(10) for a donor, varchar(20) for an organisation).</summary>
            public const string PhoneNumber = "@PhoneNumber";

            /// <summary>The date of birth (date).</summary>
            public const string DateOfBirth = "@DateOfBirth";

            /// <summary>The first line of the physical address (varchar(100)).</summary>
            public const string PhysicalAddress1 = "@PhysicalAddress1";

            /// <summary>The second line of the physical address (varchar(100)).</summary>
            public const string PhysicalAddress2 = "@PhysicalAddress2";

            /// <summary>The physical city (varchar(50)).</summary>
            public const string PhysicalCity = "@PhysicalCity";

            /// <summary>The physical state (dbo.States_Full.ID).</summary>
            public const string PhysicalState = "@PhysicalState";

            /// <summary>The physical zip code (varchar(10)).</summary>
            public const string PhysicalZipCode = "@PhysicalZipCode";

            /// <summary>The physical country (dbo.Countries.ID).</summary>
            public const string PhysicalCountry = "@PhysicalCountry";

            /// <summary>1 when the mailing address is the physical address.</summary>
            public const string SameAsPhysicalAddress = "@SameAsPhysicalAddress";

            /// <summary>The first line of the mailing address (varchar(100)).</summary>
            public const string MailingAddress1 = "@MailingAddress1";

            /// <summary>The second line of the mailing address (varchar(100)).</summary>
            public const string MailingAddress2 = "@MailingAddress2";

            /// <summary>The mailing city (varchar(50)).</summary>
            public const string MailingCity = "@MailingCity";

            /// <summary>The mailing state (dbo.States_Full.ID).</summary>
            public const string MailingState = "@MailingState";

            /// <summary>The mailing zip code (varchar(10)).</summary>
            public const string MailingZipCode = "@MailingZipCode";

            /// <summary>The mailing country (dbo.Countries.ID).</summary>
            public const string MailingCountry = "@MailingCountry";

            /// <summary>The education level (varchar(250)).</summary>
            public const string EducationLevel = "@EducationLevel";

            /// <summary>The college attended (varchar(250)).</summary>
            public const string CollegeAttended = "@CollegeAttended";

            /// <summary>The high school attended (varchar(250)).</summary>
            public const string HighSchoolAttended = "@HighSchoolAttended";

            /// <summary>The occupation (varchar(250)).</summary>
            public const string Occupation = "@Occupation";

            /// <summary>The interests (varchar(250)).</summary>
            public const string Interests = "@Interests";

            /// <summary>The server-generated file name of a stored photo (dbo.UserDetails.Image varchar(250)).</summary>
            public const string Image = "@Image";

            /// <summary>A table-valued parameter of access rights (Donor.OrganizationAccessRightList or Donor.DonorAccessList).</summary>
            public const string AccessList = "@AccessList";

            /// <summary>An organisation (dbo.Organizations.OrganizationId) named by the request (Organization, Subscription).</summary>
            public const string OrganizationId = "@OrganizationId";

            /// <summary>A group (Donor.GroupsDetails.GroupId) named by the request (Donor, Group, Subscription).</summary>
            public const string GroupId = "@GroupId";

            /// <summary>1 accepts an invitation, 0 rejects it (Group, Membership).</summary>
            public const string Accept = "@Accept";

            /// <summary>The first day of a date filter (date): the join date of the donor list (Donor), the start date of the event list (Event).</summary>
            public const string DateFrom = "@DateFrom";

            /// <summary>The last day of a date filter (date): the join date of the donor list (Donor), the start date of the event list (Event).</summary>
            public const string DateTo = "@DateTo";

            /// <summary>1 also lists the deleted rows (Event picker, Category list).</summary>
            public const string IncludeDeleted = "@IncludeDeleted";

            /// <summary>A member of the organisation (dbo.UserDetails.UserId): the member the Admin acts on (Donor), the donor of an in-hand donation (InHand), the donor of a history or single donor view (Donation).</summary>
            public const string DonorId = "@DonorId";

            /// <summary>An event (Donor.Event.EventId; 0 = an organisation donation for InHand and Donation).</summary>
            public const string EventId = "@EventId";

            /// <summary>A description: of an event (Donor.Event.Description nvarchar(500)), of an in-hand donation (Donor.InKindOrCashInHand.Description).</summary>
            public const string Description = "@Description";

            /// <summary>A charitable donation category (Donor.OrgDonationPurposeCategory.CategoryId; Category, InHand).</summary>
            public const string CategoryId = "@CategoryId";

            /// <summary>1 individual, 2 group (Donor.InKindOrCashInHand.DonorTypeId, Donor.Donations.DonorTypeId; InHand, Donation, Giving).</summary>
            public const string DonorTypeId = "@DonorTypeId";

            /// <summary>An online donation (Donor.Donations.DonationId): a money pledge of the caller (Commitment), the donation a gateway result is applied to (Giving, Payment).</summary>
            public const string DonationId = "@DonationId";

            /// <summary>An amount (decimal(18,2)): the cash or cheque amount or the estimate of a free-text gift (InHand), the amount of an online donation (Giving).</summary>
            public const string Amount = "@Amount";

            /// <summary>A payment status (Donor.PaymentStatus 0 to 7) of Donor.usp_Payment_Manage, called by Giving (a gateway result) and Payment (a callback).</summary>
            public const string PaymentStatusId = "@PaymentStatusId";

            /// <summary>The provider's transaction reference (varchar(100)) of Donor.usp_Payment_Manage (Giving, Payment).</summary>
            public const string ProviderReference = "@ProviderReference";

            /// <summary>The provider's reason of a rejected payment (nvarchar(250)) of Donor.usp_Payment_Manage (Giving, Payment).</summary>
            public const string FailedReason = "@FailedReason";

            /// <summary>An event status: 1 Planning, 2 Active, 3 Completed, 4 Suspended (the stored value on a save, the shown value as a list filter; Event, EventDonor).</summary>
            public const string StatusId = "@StatusId";

            /// <summary>An image of an event (Donor.EventImage.EventImageId; Event, EventDonor).</summary>
            public const string EventImageId = "@EventImageId";

            /// <summary>A survey (Survey.SurveyDetails.SurveyId; Survey, SurveyAnswer, SurveyReport, SurveyShare).</summary>
            public const string SurveyId = "@SurveyId";

            /// <summary>The shown status of the event a list is filtered on (1 to 4; Donation, DonationReport).</summary>
            public const string EventStatusId = "@EventStatusId";

            /// <summary>An active flag (bit): the My Giving recurring tab, 1 active, 0 inactive (Giving).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The MattMoney id of an organisation (Donor.PaymentOrganization.ProviderOrganizationId; PaymentSettings).</summary>
            public const string ProviderOrganizationId = "@ProviderOrganizationId";

            /// <summary>The OrgKey MattMoney issued to an organisation (nvarchar(200), stored only encrypted; PaymentSettings).</summary>
            public const string OrgKey = "@OrgKey";

            /// <summary>The passphrase the OrgKeys are encrypted with (MattMoney:OrgKeyEncryptionKey, nvarchar(128); PaymentSettings and every MattMoney call).</summary>
            public const string EncryptionKey = "@EncryptionKey";

            /// <summary>A saved payment method (Donor.PaymentMethod.PaymentMethodId; PaymentMethod, Giving and Payment: the method a donation was charged to).</summary>
            public const string PaymentMethodId = "@PaymentMethodId";

            /// <summary>MattMoney's fuzeID of a sale, void or refund (bigint; Giving, Payment).</summary>
            public const string ProviderFuzeId = "@ProviderFuzeId";

            /// <summary>A kind: the tab of the donation report, 1 Cash / Online Transfers, 2 Gifts (DonationReport); 1 Void, 2 Refund of a reversal (Payment).</summary>
            public const string Kind = "@Kind";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures (Donor.usp_Authentication_GetUser, _GetAccess, _ChangePassword and
        /// Donor.usp_PasswordReset_Manage) that no other controller uses (UserId and RoleId are in Common).
        /// </summary>
        public static class Authentication
        {
            /// <summary>The current password of a password change.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change or reset.</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The SHA-256 of a reset token as lower-case hexadecimal (char(64)).</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>Minutes a reset token stays valid (PasswordResetLimits.ExpiryMinutes).</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";

            /// <summary>The most reset requests in the window (PasswordResetLimits.MaxRequests).</summary>
            public const string MaxRequests = "@MaxRequests";

            /// <summary>The window of the reset rate limit in minutes (PasswordResetLimits.WindowMinutes).</summary>
            public const string WindowMinutes = "@WindowMinutes";
        }

        /// <summary>
        /// Parameters of the DonorController procedure (Donor.usp_Donor_Manage) that no other controller uses.
        /// </summary>
        /// <summary>
        /// Parameters of the GroupController procedure (Donor.usp_Group_Manage) that no other controller uses.
        /// </summary>
        public static class Group
        {
            /// <summary>The group name (Donor.GroupsDetails.GroupName nvarchar(100)).</summary>
            public const string GroupName = "@GroupName";

            /// <summary>The purpose of the group (Donor.GroupsDetails.Purpose nvarchar(1000)).</summary>
            public const string Purpose = "@Purpose";

            /// <summary>1 for a family group, 0 for a friends group (stored on create only, legacy).</summary>
            public const string IsFamilyGroup = "@IsFamilyGroup";

            /// <summary>A member row of the group (Donor.DonorGroupMembers.GMemberId).</summary>
            public const string MemberId = "@MemberId";

            /// <summary>A pending invitation of an unknown e-mail (Donor.Ref_NewGroupMemberDetails.Id).</summary>
            public const string InvitationId = "@InvitationId";

            /// <summary>The e-mails to invite (table type Donor.GroupMemberList).</summary>
            public const string Members = "@Members";

            /// <summary>The admin flag and relation type of members (table type Donor.GroupMemberUpdateList).</summary>
            public const string MemberUpdates = "@MemberUpdates";
        }

        /// <summary>
        /// Parameters of the MembershipController procedure (Donor.usp_Membership_Manage) that no other controller uses.
        /// </summary>
        public static class Membership
        {
            /// <summary>The list asked for: 1 Referred (accepted memberships), 2 Invited.</summary>
            public const string Status = "@Status";

            /// <summary>The caller's membership row of another organisation (Donor.Ref_DonorDetails.Ref_DonorId).</summary>
            public const string MembershipId = "@MembershipId";
        }

        /// <summary>
        /// Parameters of the SubscriptionController procedure (Donor.usp_Subscription_Manage) that no other controller uses.
        /// </summary>
        public static class Subscription
        {
            /// <summary>The new subscription value (1 subscribed, 0 unsubscribed).</summary>
            public const string IsSubscribed = "@IsSubscribed";
        }

        /// <summary>
        /// Parameters of the EventController procedure (Donor.usp_Event_Manage) that no other controller uses.
        /// </summary>
        public static class Event
        {
            /// <summary>The event name (Donor.Event.EventName nvarchar(50)).</summary>
            public const string EventName = "@EventName";

            /// <summary>The start date (date).</summary>
            public const string StartDate = "@StartDate";

            /// <summary>The start time (time(0)).</summary>
            public const string StartTime = "@StartTime";

            /// <summary>The end date (date).</summary>
            public const string EndDate = "@EndDate";

            /// <summary>The end time (time(0)).</summary>
            public const string EndTime = "@EndTime";

            /// <summary>The location (Donor.Event.Location nvarchar(50)).</summary>
            public const string Location = "@Location";

            /// <summary>1 for a fund-raising event.</summary>
            public const string IsFundRaising = "@IsFundRaising";

            /// <summary>The fund-raising target (decimal(18,2)).</summary>
            public const string TargetAmount = "@TargetAmount";

            /// <summary>1 for a global share event.</summary>
            public const string IsGlobalShare = "@IsGlobalShare";

            /// <summary>The whole item list of the form (table type Donor.EventItemList).</summary>
            public const string Items = "@Items";

            /// <summary>The server-generated file name of a stored image (Donor.EventImage.FileName varchar(100)).</summary>
            public const string FileName = "@FileName";
        }

        /// <summary>
        /// Parameters of the CategoryController procedure (Donor.usp_Category_Manage) that no other controller uses.
        /// </summary>
        public static class Category
        {
            /// <summary>The category name (Donor.OrgDonationPurposeCategory.CategoryName nvarchar(100)).</summary>
            public const string CategoryName = "@CategoryName";
        }

        /// <summary>
        /// Parameters of the InHandController procedure (Donor.usp_InHand_Manage) that no other controller uses.
        /// </summary>
        public static class InHand
        {
            /// <summary>1 when the donor is typed in (a new donor, or an e-mail that already has an account).</summary>
            public const string IsNewDonor = "@IsNewDonor";

            /// <summary>1 for an organisation donation (a category), 0 for an event donation.</summary>
            public const string IsOrgDonation = "@IsOrgDonation";

            /// <summary>1 cash, 2 gift, 3 cheque (Donor.InKindOrCashInHand.DonationType).</summary>
            public const string DonationType = "@DonationType";

            /// <summary>The free-text gift type (varchar(100)).</summary>
            public const string GiftType = "@GiftType";

            /// <summary>The free-text gift quantity.</summary>
            public const string GiftQuantity = "@GiftQuantity";

            /// <summary>The item lines of an in-kind gift (table type Donor.InKindLineList).</summary>
            public const string Lines = "@Lines";

            /// <summary>The cheque number (varchar(30), digits).</summary>
            public const string ChequeNumber = "@ChequeNumber";

            /// <summary>The account number (varchar(30), digits).</summary>
            public const string AccountNumber = "@AccountNumber";

            /// <summary>The cheque date (date).</summary>
            public const string ChequeDate = "@ChequeDate";
        }

        /// <summary>
        /// Parameters of the DonationController procedure (Donor.usp_Donation_Manage) that no other controller uses.
        /// </summary>
        public static class Donation
        {
            /// <summary>The cheque (Donor.Ref_InHandChequeDetails.Ref_InHandChequeId).</summary>
            public const string ChequeId = "@ChequeId";

            /// <summary>1 approves a Submitted cheque, 0 rejects it.</summary>
            public const string Approve = "@Approve";

            /// <summary>The reason of a rejected cheque (nvarchar(500)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The donor or the group a list is filtered on (by @DonorTypeId).</summary>
            public const string DonatedBy = "@DonatedBy";
        }

        /// <summary>
        /// Parameters of the CommitmentController actions of Donor.usp_Commitment_Manage that no other controller uses.
        /// </summary>
        public static class Commitment
        {
            /// <summary>The pledge lines of a save (table type Donor.PledgeLineList).</summary>
            public const string PledgeLines = "@PledgeLines";

            /// <summary>An item pledge of the caller (Donor.Commitments.CommitmentId).</summary>
            public const string CommitmentId = "@CommitmentId";
        }

        /// <summary>
        /// Parameters of the GivingController procedure (Donor.usp_Giving_Manage) that no other controller uses.
        /// </summary>
        public static class Giving
        {
            /// <summary>1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually (tinyint).</summary>
            public const string DonationFrequency = "@DonationFrequency";

            /// <summary>The date of a scheduled one-time donation (date).</summary>
            public const string TransactionOn = "@TransactionOn";

            /// <summary>The first day of a recurring donation (date).</summary>
            public const string EffectiveFrom = "@EffectiveFrom";

            /// <summary>The last day of a recurring donation (date).</summary>
            public const string AuthorizedUntil = "@AuthorizedUntil";

            /// <summary>The weekdays of a weekly donation (char(7), Monday first, '1' = a day).</summary>
            public const string RecurringDays = "@RecurringDays";

            /// <summary>The day of month (1 to 28) of a monthly or annual donation (tinyint).</summary>
            public const string RecurringDate = "@RecurringDate";

            /// <summary>The prayer intention (varchar(200)).</summary>
            public const string PrayerIntention = "@PrayerIntention";

            /// <summary>The schedule edited, stopped or read for edit (dbo.RecurringTransactions.RecurringTransactionId, int).</summary>
            public const string ScheduleId = "@ScheduleId";

            /// <summary>The first day whose open instalments a stop cancels (date).</summary>
            public const string StopOn = "@StopOn";

            /// <summary>The reason of a stop (nvarchar(200)).</summary>
            public const string Comments = "@Comments";

            /// <summary>The My Giving filter Is Online Donation (bit; NULL = all).</summary>
            public const string IsOnline = "@IsOnline";

            /// <summary>The My Giving filter donation type 1 to 5 (int; NULL = all).</summary>
            public const string DonationTypeId = "@DonationTypeId";

            /// <summary>The My Giving filter status 1 Processing, 2 Funded, 3 Cancelled (int; NULL = all).</summary>
            public const string StatusGroupId = "@StatusGroupId";

            /// <summary>The Failed Donations tab: 1 online, 2 in-hand cheques (int).</summary>
            public const string ListKind = "@ListKind";
        }

        /// <summary>
        /// Parameters of the PaymentSettingsController procedure (Donor.usp_PaymentProvider_Manage ActionId 3) that no other controller uses.
        /// </summary>
        public static class PaymentSettings
        {
            /// <summary>Whether the organisation takes cards (bit).</summary>
            public const string IsCardEnabled = "@IsCardEnabled";

            /// <summary>The AppKey of the organisation's product at MattMoney (nvarchar(200), stored only encrypted).</summary>
            public const string AppKey = "@AppKey";

            /// <summary>Whether the organisation takes bank accounts (eCheck / ACH, bit).</summary>
            public const string IsAchEnabled = "@IsAchEnabled";
        }

        /// <summary>
        /// Parameters of the PaymentMethodController procedure (Donor.usp_PaymentMethod_Manage) that no other controller uses.
        /// </summary>
        public static class PaymentMethod
        {
            /// <summary>The method type: 1 Card, 2 eCheck (tinyint).</summary>
            public const string MethodType = "@MethodType";

            /// <summary>MattMoney's account token (varchar(25)).</summary>
            public const string Token = "@Token";

            /// <summary>MattMoney's secondary token (varchar(25)).</summary>
            public const string TokenSf = "@TokenSf";

            /// <summary>The last 4 digits (char(4)).</summary>
            public const string Last4 = "@Last4";

            /// <summary>The card type: 1 American Express, 2 Discover, 3 MasterCard, 4 Visa (tinyint).</summary>
            public const string CardType = "@CardType";

            /// <summary>The card's expiry month (tinyint).</summary>
            public const string ExpirationMonth = "@ExpirationMonth";

            /// <summary>The card's expiry year (smallint).</summary>
            public const string ExpirationYear = "@ExpirationYear";

            /// <summary>The bank account's holder type: 0 Personal, 1 Business (tinyint).</summary>
            public const string AchHolderType = "@AchHolderType";

            /// <summary>The holder's first name (nvarchar(32)).</summary>
            public const string HolderFirstName = "@HolderFirstName";

            /// <summary>The holder's last name (nvarchar(32)).</summary>
            public const string HolderLastName = "@HolderLastName";
        }

        /// <summary>
        /// Parameters of the PaymentController procedures (Donor.usp_PaymentRefund_Manage, the void and refund of an Admin) and of the daily job of
        /// the automatic instalments (Donor.usp_Payment_Manage ActionId 3) that no other controller uses.
        /// </summary>
        public static class Payment
        {
            /// <summary>MattMoney's statusCode of a void or refund (int).</summary>
            public const string StatusCode = "@StatusCode";

            /// <summary>MattMoney's statusMessage of a void or refund (nvarchar(250)).</summary>
            public const string StatusMessage = "@StatusMessage";

            /// <summary>The day the job runs for (date, server clock).</summary>
            public const string Today = "@Today";

            /// <summary>The oldest instalment date the job still charges (date).</summary>
            public const string EarliestDate = "@EarliestDate";

            /// <summary>The most instalments one run claims (int).</summary>
            public const string BatchSize = "@BatchSize";

            /// <summary>The claimed void or refund attempt (int, Donor.PaymentRefund.RefundId, script 068).</summary>
            public const string RefundId = "@RefundId";

            /// <summary>The minutes after which an unanswered claim of a void or refund expires (int, script 068).</summary>
            public const string ExpiryMinutes = "@ExpiryMinutes";
        }

        /// <summary>
        /// Parameters of the WishlistController procedure (Donor.usp_Wishlist_Manage) that no other controller uses.
        /// </summary>
        public static class Wishlist
        {
            /// <summary>The wishlist row a remove names (Donor.MyWishlist.WishlistId, int).</summary>
            public const string WishlistId = "@WishlistId";
        }

        /// <summary>
        /// Parameters of the EventSettingController actions of Donor.usp_EventDonor_Manage that no other controller uses.
        /// </summary>
        public static class EventSetting
        {
            /// <summary>The switches of a settings save (table type Donor.EventSettingList).</summary>
            public const string Settings = "@Settings";
        }

        /// <summary>
        /// Parameters of the EventShareController procedure (Donor.usp_EventShare_Manage) that no other controller uses.
        /// </summary>
        public static class EventShare
        {
            /// <summary>The channel of a share: 1 Facebook, 2 Twitter, 3 Email (tinyint).</summary>
            public const string Channel = "@Channel";

            /// <summary>The hashed links of a share (table type Donor.ShareLinkList).</summary>
            public const string Links = "@Links";

            /// <summary>The SHA-256 hash of a share token as 64 hexadecimal characters (char(64)).</summary>
            public const string TokenHash = "@TokenHash";

            /// <summary>The groups of a group share (table type Donor.IdList).</summary>
            public const string Groups = "@Groups";
        }

        /// <summary>
        /// Parameters of the PledgeController actions of Donor.usp_Commitment_Manage that no other controller uses.
        /// </summary>
        public static class Pledge
        {
            /// <summary>The receipt lines of a confirmation (table type Donor.ReceiptLineList).</summary>
            public const string Receipts = "@Receipts";
        }

        /// <summary>
        /// Parameters of the DonorImportController procedure (Donor.usp_DonorImport_Manage) that no other controller uses.
        /// </summary>
        public static class DonorImport
        {
            /// <summary>The e-mails whose status is asked for (table type Donor.ImportEmailList).</summary>
            public const string Emails = "@Emails";

            /// <summary>The validated rows of an import (table type Donor.DonorImportRow).</summary>
            public const string Rows = "@Rows";
        }

        /// <summary>
        /// Parameters of the FeedbackController procedure (Donor.usp_Feedback_Manage) that no other controller uses.
        /// </summary>
        public static class Feedback
        {
            /// <summary>The feedback type: 1 Appreciation, 2 Improvement, 3 Positive Notes.</summary>
            public const string FeedbackTypeId = "@FeedbackTypeId";

            /// <summary>The feedback text (nvarchar(500)).</summary>
            public const string Text = "@Feedback";

            /// <summary>The feedback a reply is for.</summary>
            public const string FeedbackId = "@FeedbackId";

            /// <summary>The reply text (varchar(500)).</summary>
            public const string Response = "@Response";
        }

        /// <summary>
        /// Parameters of the SurveyController procedure (Donor.usp_Survey_Manage) that no other controller uses.
        /// </summary>
        public static class Survey
        {
            /// <summary>The survey title (varchar(100)).</summary>
            public const string SurveyTitle = "@SurveyTitle";

            /// <summary>The questions of a save (table type Donor.SurveyQuestionList).</summary>
            public const string Questions = "@Questions";

            /// <summary>The options of a save (table type Donor.SurveyOptionList).</summary>
            public const string Options = "@Options";
        }

        /// <summary>
        /// Parameters of the SurveySettingController procedure (Donor.usp_SurveySetting_Manage).
        /// </summary>
        public static class SurveySetting
        {
            /// <summary>Whether the default survey is enabled for the organisation.</summary>
            public const string IsDefaultEnabled = "@IsDefaultEnabled";

            /// <summary>Whether the event surveys are enabled for the organisation.</summary>
            public const string IsEventEnabled = "@IsEventEnabled";
        }

        /// <summary>
        /// Parameters of the SurveyAnswerController procedure (Donor.usp_SurveyAnswer_Manage) that no other controller uses.
        /// </summary>
        public static class SurveyAnswer
        {
            /// <summary>The answers of a save (table type Donor.SurveyAnswerList).</summary>
            public const string Answers = "@Answers";
        }

        /// <summary>
        /// Parameters of the SurveyReportController procedure (Donor.usp_SurveyReport_Manage) that no other controller uses.
        /// </summary>
        public static class SurveyReport
        {
            /// <summary>The question filter.</summary>
            public const string QuestionId = "@QuestionId";

            /// <summary>The option filter (with a question).</summary>
            public const string OptionId = "@OptionId";
        }

        /// <summary>
        /// Parameters of the SurveyShareController procedure (Donor.usp_SurveyShare_Manage).
        /// </summary>
        public static class SurveyShare
        {
            /// <summary>The chosen donors (table type Donor.IdList).</summary>
            public const string Donors = "@Donors";

            /// <summary>The chosen groups (table type Donor.IdList).</summary>
            public const string Groups = "@Groups";

            /// <summary>The recipients with their token hashes (table type Donor.SurveyShareRecipientList).</summary>
            public const string Recipients = "@Recipients";

            /// <summary>The SHA-256 hash of a share token as hexadecimal text.</summary>
            public const string TokenHash = "@TokenHash";
        }

        /// <summary>
        /// Parameters of the DonorReportController procedure (Donor.usp_DonorReport_Manage) that no other controller uses.
        /// </summary>
        public static class DonorReport
        {
            /// <summary>The state filter (dbo.States_Full.ID on PhysicalState).</summary>
            public const string StateId = "@StateId";

            /// <summary>The donor status filter: 0 Active, 1 Inactive, NULL All.</summary>
            public const string IsDeleted = "@IsDeleted";

            /// <summary>The fewest donated events.</summary>
            public const string EventsFrom = "@EventsFrom";

            /// <summary>The most donated events.</summary>
            public const string EventsTo = "@EventsTo";

            /// <summary>The smallest funds donated.</summary>
            public const string AmountFrom = "@AmountFrom";

            /// <summary>The largest funds donated.</summary>
            public const string AmountTo = "@AmountTo";

            /// <summary>The whole years of membership (0 = Below 1 Year).</summary>
            public const string AssociationYears = "@AssociationYears";
        }
    }
}
