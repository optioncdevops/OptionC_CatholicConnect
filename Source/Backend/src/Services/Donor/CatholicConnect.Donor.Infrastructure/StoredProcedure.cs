namespace CatholicConnect.Donor.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the Donor microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the Donor schema (Donor.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is Donor.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is Donor.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose} (for example DonorManage), with the feature's XML doc that lists the
    ///   ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/Optionccom_ed (the Donor database optionccom_ed).
    /// </summary>
    /// <example>
    /// <code>
    /// /// &lt;summary&gt;Donor operations selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id, 5 get list).&lt;/summary&gt;
    /// public const string DonorManage = "Donor.usp_Donor_Manage";
    /// // in the repository: await dapperHandler.QueryAsync&lt;DonorResult&gt;(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
    /// </code>
    /// </example>
    public static class StoredProcedure
    {
        /// <summary>One account with its held roles, the organisations to choose from and the menu of the active role, in four result sets (script 005).</summary>
        public const string AuthenticationGetUser = "Donor.usp_Authentication_GetUser";

        /// <summary>Whether the signed-in user still holds the role of the token in the organisation of the token with an active licence (script 005).</summary>
        public const string AuthenticationGetAccess = "Donor.usp_Authentication_GetAccess";

        /// <summary>Changes the signed-in user's password when the current one matches (script 005).</summary>
        public const string AuthenticationChangePassword = "Donor.usp_Authentication_ChangePassword";

        /// <summary>Forgot / reset password selected by @ActionId: 1 create a token, 2 read a token, 3 reset the password (script 004).</summary>
        public const string PasswordResetManage = "Donor.usp_PasswordReset_Manage";

        /// <summary>Public sign-up selected by @ActionId: 1 organisations open for sign-up, 2 check an e-mail, 3 sign up (script 005).</summary>
        public const string RegistrationManage = "Donor.usp_Registration_Manage";

        /// <summary>Look-up lists selected by @ActionId: 1 states, 2 countries, 3 relation types (script 009).</summary>
        public const string LookupGet = "Donor.usp_Lookup_Get";

        /// <summary>Donors of the Admin's organisation selected by @ActionId: 1 create, 2 update, 3 delete, 4 get, 5 list, 6 change role, 7 rights list, 8 save rights, 9 group list, 10 group members, 11 set photo, 12 set password (script 010).</summary>
        public const string DonorManage = "Donor.usp_Donor_Manage";

        /// <summary>The signed-in user's own profile selected by @ActionId: 2 update, 4 get, 6 set photo (1, 3 and 5 reserved; script 010).</summary>
        public const string ProfileManage = "Donor.usp_Profile_Manage";

        /// <summary>The signed-in donor's groups selected by @ActionId: 1 create, 2 update, 3 delete, 4 get, 5 created groups, 6 referred groups, 7 invite, 8 update members, 9 respond, 10 exit, 11 remove member, 12 pending invitations, 13 delete a pending invitation, 14 mark read (script 012).</summary>
        public const string GroupManage = "Donor.usp_Group_Manage";

        /// <summary>The signed-in donor's organisations selected by @ActionId: 1 list (Referred / Invited), 2 respond (script 012).</summary>
        public const string MembershipManage = "Donor.usp_Membership_Manage";

        /// <summary>The signed-in donor's subscriptions selected by @ActionId: 1 list, 2 organisation history, 3 group history, 4 set organisation, 5 set group, 6 organisation logo (script 012).</summary>
        public const string SubscriptionManage = "Donor.usp_Subscription_Manage";

        /// <summary>The Import Donors wizard of the Admin's organisation selected by @ActionId: 1 check e-mails, 2 commit, 3 revert list, 4 revert (script 011).</summary>
        public const string DonorImportManage = "Donor.usp_DonorImport_Manage";

        /// <summary>Donor's own events of the Admin's organisation selected by @ActionId: 1 create, 2 update, 3 delete, 4 get, 5 list, 6 add image, 7 delete image, 8 image file name, 9 event picker (script 013).</summary>
        public const string EventManage = "Donor.usp_Event_Manage";

        /// <summary>Charitable organisation donation categories of the Admin's organisation selected by @ActionId: 1 create, 2 update, 3 delete, 4 get, 5 list, 6 picker (script 014).</summary>
        public const string CategoryManage = "Donor.usp_Category_Manage";

        /// <summary>In-hand donations of the Admin's organisation selected by @ActionId: 1 create (optional new donor, header and child rows), 2 form lists (donors, groups), 3 joined members of a group (script 015).</summary>
        public const string InHandManage = "Donor.usp_InHand_Manage";

        /// <summary>Donation lists of the Admin's organisation selected by @ActionId: 1 cheque status, 2 online list, 3 online history, 4 in-hand list, 5 cheque list, 6 single donor, 7 group donations (script 016).</summary>
        public const string DonationManage = "Donor.usp_Donation_Manage";

        /// <summary>Pledges selected by @ActionId: donor 1 save pledges, 2 event picker, 3 delete own, 4 pledge form, 5 my list; Admin 6 pledges list, 7 pledge status, 8 confirmation load, 9 confirm (script 017).</summary>
        public const string CommitmentManage = "Donor.usp_Commitment_Manage";

        /// <summary>Payment statuses of online donations selected by @ActionId: 1 apply a gateway result to a donation, 2 apply a webhook update (idempotent per reference and status), 3 claim the due automatic instalments, 4 find a payment by MattMoney reference; forward transitions and the later moves of contract v3 only (scripts 019, 065).</summary>
        public const string PaymentManage = "Donor.usp_Payment_Manage";

        /// <summary>The MattMoney set-up of organisations selected by @ActionId: 1 the decrypted key of an organisation, 2 the settings shown to its Admin (no key), 3 save the settings (key encrypted, dbo.MattMoneyDetails mirrored) (script 065).</summary>
        public const string PaymentProviderManage = "Donor.usp_PaymentProvider_Manage";

        /// <summary>The saved payment methods of donors selected by @ActionId: 1 add or revive, 2 make Primary, 3 delete (soft, not the Primary), 4 one method with its token, 5 the list (no token), 6 the Primary with its token (script 065).</summary>
        public const string PaymentMethodManage = "Donor.usp_PaymentMethod_Manage";

        /// <summary>The voids and refunds of an Admin selected by @ActionId: 1 a donation of the Admin's organisation with its references and token, 2 complete a claimed attempt (success: Cancelled / Reversal), 3 claim the donation for one void or refund (scripts 065, 068).</summary>
        public const string PaymentRefundManage = "Donor.usp_PaymentRefund_Manage";

        /// <summary>Make Donation of the signed-in donor selected by @ActionId: 1 create a one-time donation or a schedule with its instalments, 4 the form (script 020; 2, 3, 5 to 8 are added by slice B).</summary>
        public const string GivingManage = "Donor.usp_Giving_Manage";

        /// <summary>My Wishlist of the signed-in donor selected by @ActionId: 1 add (restore a removed row; AlreadyAdded), 2 remove an own row, 3 list (paged, Goal, Raised, the payment check data, the joined groups), 4 count (script 023).</summary>
        public const string WishlistManage = "Donor.usp_Wishlist_Manage";

        /// <summary>Donor events, upcoming events and Event Settings selected by @ActionId: 1 donor event list (paged), 2 event details with its images, 3 image file name of an event the caller may see, 4 upcoming events (Admin, paged), 5 settings list (Admin, paged), 6 save settings (Admin, typed list; script 024).</summary>
        public const string EventDonorManage = "Donor.usp_EventDonor_Manage";

        /// <summary>Event sharing selected by @ActionId: 1 create links (social, e-mail), 2 resolve a link (anonymous: the two names), 3 accept a link (referral and membership), 4 group picker, 5 share to groups, 6 shared events of the caller's groups (paged; script 026).</summary>
        public const string EventShareManage = "Donor.usp_EventShare_Manage";

        /// <summary>The Invited Tree and the Giving Tree selected by @ActionId: 1 Invited Tree events, 2 Invited Tree (Donor), 3 Giving Tree events, 4 Giving Tree (Admin; script 027).</summary>
        public const string EventTreeManage = "Donor.usp_EventTree_Manage";

        /// <summary>Donor feedback and the Admin's replies selected by @ActionId: 1 save, 2 my organisations, 3 event picker, 4 my feedback (Donor); 5 donor summary, 6 feedback list, 7 donor picker, 8 reply (Admin; script 028).</summary>
        public const string FeedbackManage = "Donor.usp_Feedback_Manage";

        /// <summary>The survey builder selected by @ActionId: 1 create, 2 update, 3 delete, 4 get by id, 5 list, 6 event picker, 7 default survey id, 8 Default Survey tab, 9 set image, 10 image for a read (script 029).</summary>
        public const string SurveyManage = "Donor.usp_Survey_Manage";

        /// <summary>The organisation's Survey Settings selected by @ActionId: 1 get, 2 save (script 029).</summary>
        public const string SurveySettingManage = "Donor.usp_SurveySetting_Manage";

        /// <summary>Answering a survey selected by @ActionId: 1 the survey of an event, 2 save, 3 my answered surveys, 4 my answers (script 030).</summary>
        public const string SurveyAnswerManage = "Donor.usp_SurveyAnswer_Manage";

        /// <summary>The survey reports selected by @ActionId: 1 survey picker, 2 summary, 3 respondents, 4 export rows (script 031).</summary>
        public const string SurveyReportManage = "Donor.usp_SurveyReport_Manage";

        /// <summary>Survey sharing selected by @ActionId: 1 donor picker, 2 group picker, 3 resolve recipients, 4 share, 5 resolve a link (anonymous), 6 open a link (script 032).</summary>
        public const string SurveyShareManage = "Donor.usp_SurveyShare_Manage";

        /// <summary>The Donor List and Top Donor reports selected by @ActionId: 1 filter bounds, 2 Donor List, 3 Top Donors (script 034).</summary>
        public const string DonorReportManage = "Donor.usp_DonorReport_Manage";

        /// <summary>The donation reports selected by @ActionId: 1 Event Based, 2 Organization Based, 3 Donation By Family, 4 Donation By Individuals (script 035).</summary>
        public const string DonationReportManage = "Donor.usp_DonationReport_Manage";

        /// <summary>The Admin Failed Donations report selected by @ActionId: 1 Online Donations, 2 Check Donations (script 036).</summary>
        public const string FailedDonationReportManage = "Donor.usp_FailedDonationReport_Manage";

        /// <summary>The Donor Groups report selected by @ActionId: 1 group picker, 2 Donor Groups (script 037).</summary>
        public const string GroupReportManage = "Donor.usp_GroupReport_Manage";

        /// <summary>The dashboards selected by @ActionId: 1 Donor dashboard, 2 Admin dashboard, 3 Super Admin counters, 4 donor notifications (script 039).</summary>
        public const string DashboardManage = "Donor.usp_Dashboard_Manage";

        /// <summary>The table type of the recipients of a survey share (DonorId int, TokenHash char(64); script 032).</summary>
        public const string SurveyShareRecipientListType = "Donor.SurveyShareRecipientList";

        /// <summary>The table type of the questions of a survey save (RowNo int, QuestionId int (0 = new), QuestionText nvarchar(200), QuestionType tinyint, SortOrder int; script 029, nvarchar since 051).</summary>
        public const string SurveyQuestionListType = "Donor.SurveyQuestionList";

        /// <summary>The table type of the options of a survey save (RowNo int, SortOrder tinyint, OptionText nvarchar(100); script 029).</summary>
        public const string SurveyOptionListType = "Donor.SurveyOptionList";

        /// <summary>The table type of the answers of a survey answer save (QuestionId int, OptionId int NULL, AnswerText nvarchar(100) NULL; script 030, nvarchar since 051).</summary>
        public const string SurveyAnswerListType = "Donor.SurveyAnswerList";

        /// <summary>The table type of the items of an event save (ItemId int NULL, ItemName nvarchar(50), RequiredQuantity int, Purpose nvarchar(500) NULL, DateFrom date NULL, DateTo date NULL, IsActive bit; script 013).</summary>
        public const string EventItemListType = "Donor.EventItemList";

        /// <summary>The table type of the item lines of an in-kind gift (ItemId int, Quantity int, EstimatedAmount decimal(18,2); script 015).</summary>
        public const string InKindLineListType = "Donor.InKindLineList";

        /// <summary>The table type of the lines of a pledge save (ItemId int, Quantity int, CommittedOn date NULL; script 017).</summary>
        public const string PledgeLineListType = "Donor.PledgeLineList";

        /// <summary>The table type of the lines of a pledge confirmation (CommitmentId int, Quantity int, EstimatedAmount decimal(18,2), ReceivedBy int; script 017).</summary>
        public const string ReceiptLineListType = "Donor.ReceiptLineList";

        /// <summary>The table type of the rows of an import (the 19 typed columns of the template; script 008).</summary>
        public const string DonorImportRowType = "Donor.DonorImportRow";

        /// <summary>The table type of the e-mails of an import check (Email varchar(50); script 011).</summary>
        public const string ImportEmailListType = "Donor.ImportEmailList";

        /// <summary>The table type of the e-mails to invite to a group (Email varchar(50), IsGroupAdmin bit, RelationType int NULL; script 008).</summary>
        public const string GroupMemberListType = "Donor.GroupMemberList";

        /// <summary>The table type of a members save of a group (MemberId int, IsGroupAdmin bit, RelationType int NULL; script 012).</summary>
        public const string GroupMemberUpdateListType = "Donor.GroupMemberUpdateList";

        /// <summary>The table type of the donor access rights (UserId int, IsDMSAccess bit; script 008).</summary>
        public const string DonorAccessListType = "Donor.DonorAccessList";

        /// <summary>The table type of an Event Settings save (EventId int PRIMARY KEY, IsShowRaised bit, IsEventSurvey bit; script 024).</summary>
        public const string EventSettingListType = "Donor.EventSettingList";

        /// <summary>The table type of the links of a share (TokenHash char(64) PRIMARY KEY, RecipientEmail varchar(50) NULL; script 026).</summary>
        public const string ShareLinkListType = "Donor.ShareLinkList";

        /// <summary>The table type of a list of ids (Id int PRIMARY KEY; script 008).</summary>
        public const string IdListType = "Donor.IdList";
    }
}
