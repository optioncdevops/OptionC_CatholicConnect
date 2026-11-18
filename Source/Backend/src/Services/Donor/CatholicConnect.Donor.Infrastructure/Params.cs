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

            /// <summary>The role: 1 SuperAdmin, 2 Admin, 3 Donor.</summary>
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

            /// <summary>A table-valued parameter of access rights (Donor.OrganizationAccessList or Donor.DonorAccessList).</summary>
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
        /// Parameters of the OrganizationController procedure (Donor.usp_Organization_Manage) that no other controller uses.
        /// </summary>
        public static class Organization
        {
            /// <summary>The organisation name (varchar(250)).</summary>
            public const string OrganizationName = "@OrganizationName";

            /// <summary>The organisation address (varchar(300)).</summary>
            public const string Address = "@Address";

            /// <summary>The organisation city (varchar(100)).</summary>
            public const string City = "@City";

            /// <summary>The organisation state abbreviation (varchar(50)).</summary>
            public const string State = "@State";

            /// <summary>The organisation zip code (varchar(20)).</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The organisation country name (varchar(50)).</summary>
            public const string Country = "@Country";

            /// <summary>The organisation fax, 10 digits (varchar(20)).</summary>
            public const string Fax = "@Fax";

            /// <summary>1 when the organisation has the Donor (DMS) licence switched on.</summary>
            public const string IsDMSAccess = "@IsDMSAccess";

            /// <summary>The first day of the licence (date).</summary>
            public const string DMSStartDate = "@DMSStartDate";

            /// <summary>The last day of the licence (date).</summary>
            public const string DMSEndDate = "@DMSEndDate";

            /// <summary>The server-generated file name of a stored logo (dbo.Organizations.Logo varchar(100)).</summary>
            public const string Logo = "@Logo";
        }

        /// <summary>
        /// Parameters of the DonorController procedure (Donor.usp_Donor_Manage) that no other controller uses.
        /// </summary>
        /// <summary>
        /// Parameters of the GroupController procedure (Donor.usp_Group_Manage) that no other controller uses.
        /// </summary>
        public static class Group
        {
            /// <summary>The group name (Donor.GroupsDetails.GroupName varchar(100)).</summary>
            public const string GroupName = "@GroupName";

            /// <summary>The purpose of the group (Donor.GroupsDetails.Purpose varchar(1000)).</summary>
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
            /// <summary>The category name (Donor.OrgDonationPurposeCategory.CategoryName varchar(100)).</summary>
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

            /// <summary>The reason of a rejected cheque (varchar(500)).</summary>
            public const string Reason = "@Reason";

            /// <summary>The donor or the group a list is filtered on (by @DonorTypeId).</summary>
            public const string DonatedBy = "@DonatedBy";

            /// <summary>The shown status of the event a list is filtered on (1 to 4).</summary>
            public const string EventStatusId = "@EventStatusId";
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

            /// <summary>The reason of a stop (varchar(200)).</summary>
            public const string Comments = "@Comments";

            /// <summary>The My Giving filter Is Online Donation (bit; NULL = all).</summary>
            public const string IsOnline = "@IsOnline";

            /// <summary>The My Giving filter donation type 1 to 5 (int; NULL = all).</summary>
            public const string DonationTypeId = "@DonationTypeId";

            /// <summary>The My Giving filter status 1 Processing, 2 Funded, 3 Cancelled (int; NULL = all).</summary>
            public const string StatusGroupId = "@StatusGroupId";

            /// <summary>The My Giving recurring tab: 1 active, 0 inactive (bit).</summary>
            public const string IsActive = "@IsActive";

            /// <summary>The Failed Donations tab: 1 online, 2 in-hand cheques (int).</summary>
            public const string ListKind = "@ListKind";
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
    }
}
