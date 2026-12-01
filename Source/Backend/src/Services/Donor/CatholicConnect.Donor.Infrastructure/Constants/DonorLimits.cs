namespace CatholicConnect.Donor.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the sign-in, password and sign-up inputs of the Donor app, shared by the validators and the repositories (parameter
    /// sizes). They equal the columns of the reused legacy table dbo.UserDetails (Email, FirstName and LastName are varchar(50)) and the
    /// legacy password rule (8 to 50 characters with an upper-case letter, a lower-case letter, a digit and one of !@#$%&amp;, legacy
    /// change-password.js; dbo.usp_Password_Encrypt takes nvarchar(50) in optionccom_ed).
    /// </summary>
    public static class AuthenticationLimits
    {
        /// <summary>The longest e-mail address (dbo.UserDetails.Email varchar(50)).</summary>
        public const int EmailMaxLength = 50;

        /// <summary>The longest one-time code CFR puts in the launch URL.</summary>
        public const int LaunchCodeMaxLength = 200;

        /// <summary>The shortest new password.</summary>
        public const int PasswordMinLength = 8;

        /// <summary>The longest password (the legacy limit and the parameter size of the procedures).</summary>
        public const int PasswordMaxLength = 50;

        /// <summary>The longest first or last name (dbo.UserDetails.FirstName and LastName varchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The strength rule of a new password: a lower-case letter, an upper-case letter, a digit and one of !@#$%&amp;.</summary>
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%&]).+$";

        /// <summary>
        /// The one e-mail format of every Donor form (sign-in, sign-up, forgot password, add donor, organisation, import rows, in-hand new donor,
        /// share and invite lists): letters, digits and ._%+- before the @, a domain of letters, digits, dots and hyphens, and a top-level domain of
        /// at least two letters. The frontend uses the same expression.
        /// </summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$";

        /// <summary>
        /// The no-digits rule of a first name, a last name and a city (owner decision 2026-11-25, "do what legacy does": the legacy .txtOnly
        /// rule blocks digits only): any text without a digit 0 to 9. Checked only when the value is not empty.
        /// </summary>
        public const string NoDigitsPattern = @"^[^0-9]*$";
    }

    /// <summary>
    /// Limits of the forgot / reset password flow, passed to Donor.usp_PasswordReset_Manage so the rule is written once, here.
    /// </summary>
    public static class PasswordResetLimits
    {
        /// <summary>The number of random bytes of a reset token (64 hexadecimal characters).</summary>
        public const int TokenByteLength = 32;

        /// <summary>Minutes a reset link stays valid: 24 hours, as the legacy.</summary>
        public const int ExpiryMinutes = 1440;

        /// <summary>The most reset requests one account may make in WindowMinutes.</summary>
        public const int MaxRequests = 3;

        /// <summary>The window of the rate limit, in minutes.</summary>
        public const int WindowMinutes = 15;

        /// <summary>The longest token accepted from a reset link.</summary>
        public const int TokenMaxLength = 256;

        /// <summary>The length of the SHA-256 hash of a token in hexadecimal (Access.PasswordResetRequests.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;
    }

    /// <summary>
    /// Field limits of the donor profile (Add Donor, the Admin's donor edit and My Profile), shared by the validators and the repositories
    /// (parameter sizes). They equal the columns of the reused legacy table dbo.UserDetails (FirstName, LastName, Email varchar(50);
    /// addresses varchar(100); cities varchar(50); zip codes varchar(10)); the five free-text columns are varchar(250) and keep the legacy form
    /// limits (200, 200, 100, 200, 200). Phone, home and work numbers are 10 digits (the form shows the mask (###) ###-####, the API takes
    /// and stores digits only).
    /// </summary>
    public static class ProfileLimits
    {
        /// <summary>The number of digits of a phone, home or work number.</summary>
        public const int PhoneDigits = 10;

        /// <summary>A phone, home or work number: exactly 10 digits.</summary>
        public const string PhonePattern = @"^\d{10}$";

        /// <summary>The longest address line (dbo.UserDetails.PhysicalAddress1 and the others varchar(100)).</summary>
        public const int AddressMaxLength = 100;

        /// <summary>The longest city (dbo.UserDetails.PhysicalCity and MailingCity varchar(50)).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip code (dbo.UserDetails.PhysicalZipCode and MailingZipCode varchar(10)).</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>A US zip code: 5 digits, or zip+4 (the legacy rule).</summary>
        public const string ZipCodePattern = @"^\d{5}(-\d{4})?$";

        /// <summary>The size of the free-text columns (dbo.UserDetails.EducationLevel and the others varchar(250)): the parameter size.</summary>
        public const int TextColumnLength = 250;

        /// <summary>The longest education level (the legacy form limit).</summary>
        public const int EducationLevelMaxLength = 200;

        /// <summary>The longest college attended (the legacy form limit).</summary>
        public const int CollegeAttendedMaxLength = 200;

        /// <summary>The longest high school attended (the legacy form limit).</summary>
        public const int HighSchoolAttendedMaxLength = 100;

        /// <summary>The longest occupation (the legacy form limit).</summary>
        public const int OccupationMaxLength = 200;

        /// <summary>The longest interests text (the legacy form limit).</summary>
        public const int InterestsMaxLength = 200;

        /// <summary>The lowest gender value: 1 Male (2 Female, 3 Others; none is allowed).</summary>
        public const int GenderMin = 1;

        /// <summary>The highest gender value: 3 Others.</summary>
        public const int GenderMax = 3;

        /// <summary>The size of the stored photo file name (dbo.UserDetails.Image varchar(250)).</summary>
        public const int ImageFileNameLength = 250;
    }

    /// <summary>
    /// Limits of the image uploads of the Donor app (donor photo, organisation logo; PHASE.md 2.2 D-A.39): the size, the accepted extensions
    /// and the content signatures that must match them. The stored name is generated by the server, never taken from the client.
    /// </summary>
    public static class ImageUploadLimits
    {
        /// <summary>The largest image accepted: 1 MB.</summary>
        public const long MaxBytes = 1024 * 1024;

        /// <summary>The extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The extension of a JPEG image.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The second extension of a JPEG image.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The extension of a GIF image.</summary>
        public const string GifExtension = ".gif";

        /// <summary>The number of leading bytes read to check the content signature.</summary>
        public const int SignatureLength = 8;

        /// <summary>The first bytes of a PNG file.</summary>
        public static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>The first bytes of a JPEG file.</summary>
        public static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

        /// <summary>The first bytes of a GIF file (GIF87a and GIF89a both start with GIF8).</summary>
        public static ReadOnlySpan<byte> GifSignature => [0x47, 0x49, 0x46, 0x38];
    }

    /// <summary>
    /// Limits of the multi-row saves of the directory (organisation access rights, donor access rights): the rows of one page at most.
    /// </summary>
    public static class DirectoryLimits
    {
        /// <summary>The fewest rows of an access-rights save.</summary>
        public const int AccessItemsMin = 1;

        /// <summary>The most rows of an access-rights save: one page of the largest size (Constant.Paging.MaxPageSize).</summary>
        public const int AccessItemsMax = 100;
    }

    /// <summary>
    /// Limits of the donor's groups (legacy group-add, now on the server): the columns of the reused legacy tables Donor.GroupsDetails
    /// (GroupName nvarchar(100), Purpose nvarchar(1000) since 051) and Donor.DonorGroupMembers (Email varchar(50)), the invitation batch and the relation
    /// types the legacy page offers (dbo.RelationTypes 101 Mother, 102 Father).
    /// </summary>
    public static class GroupLimits
    {
        /// <summary>The longest group name (Donor.GroupsDetails.GroupName nvarchar(100); legacy maxlength 100).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest purpose (Donor.GroupsDetails.Purpose nvarchar(1000)).</summary>
        public const int PurposeMaxLength = 1000;

        /// <summary>The fewest e-mails of one invitation.</summary>
        public const int InviteMin = 1;

        /// <summary>The most e-mails of one invitation.</summary>
        public const int InviteMax = 50;

        /// <summary>The fewest rows of a members save.</summary>
        public const int MembersMin = 1;

        /// <summary>The most rows of a members save (a group is a few dozen members).</summary>
        public const int MembersMax = 100;

        /// <summary>The relation type Mother (dbo.RelationTypes.RelationId).</summary>
        public const int RelationMother = 101;

        /// <summary>The relation type Father (dbo.RelationTypes.RelationId).</summary>
        public const int RelationFather = 102;
    }

    /// <summary>
    /// The values of the Membership list filter (the donor's organisation view): Referred = the accepted memberships, Invited = the open
    /// invitations. The text is the query value; the number is what Donor.usp_Membership_Manage takes as @Status.
    /// </summary>
    public static class MembershipLimits
    {
        /// <summary>The query value of the Referred Organization tab.</summary>
        public const string Referred = "Referred";

        /// <summary>The query value of the Invited Organization tab.</summary>
        public const string Invited = "Invited";

        /// <summary>The @Status of the Referred list.</summary>
        public const int ReferredStatus = 1;

        /// <summary>The @Status of the Invited list.</summary>
        public const int InvitedStatus = 2;
    }

    /// <summary>
    /// Limits and fixed names of the Import Donors wizard (PHASE.md 2.4, D-A.20, D-A.40): the upload rules, the one template and its 19
    /// headers, the date formats and the gender forms. The upload validator, the service and the template builder read these values; the
    /// frontend mirrors the file limits. The text limits of a row are those of <see cref="ProfileLimits"/> and <see cref="AuthenticationLimits"/>.
    /// </summary>
    public static class DonorImportLimits
    {
        /// <summary>The largest upload in bytes (2 MB).</summary>
        public const int MaxFileBytes = 2 * 1024 * 1024;

        /// <summary>The most data rows (rows with at least one filled cell, the header not counted) one file or one commit may hold.</summary>
        public const int MaxDataRows = 2000;

        /// <summary>The most worksheet rows read, the header and blank rows included; a worksheet whose used range goes further is refused as too large.</summary>
        public const int MaxSheetRows = 5001;

        /// <summary>The number of columns of the template; further columns of an upload are ignored.</summary>
        public const int ColumnCount = 19;

        /// <summary>The file extension an upload must have, lower case with the dot.</summary>
        public const string FileExtension = ".xlsx";

        /// <summary>The media type of an .xlsx workbook.</summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The download name of the template.</summary>
        public const string TemplateFileName = "DonorImport.xlsx";

        /// <summary>The name of the one worksheet of the template.</summary>
        public const string SheetName = "Donors";

        /// <summary>The Excel number format of the two date columns of the template.</summary>
        public const string DateNumberFormat = "mm/dd/yyyy";

        /// <summary>The format dates are shown in the preview and read back from text (invariant culture).</summary>
        public const string DateFormat = "MM/dd/yyyy";

        /// <summary>The formats a date cell is read in (invariant culture): a real Excel date arrives as yyyy-MM-dd, a text date as MM/dd/yyyy or M/d/yyyy.</summary>
        public static readonly string[] AcceptedDateFormats = ["yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy"];

        /// <summary>The earliest year of a date (dbo.UserDetails.DOB and JoinedDate are datetime).</summary>
        public const int MinYear = 1900;

        /// <summary>The first byte of a zip package, which every .xlsx workbook is ("P" of "PK").</summary>
        public const byte ZipFirstByte = 0x50;

        /// <summary>The second byte of a zip package ("K" of "PK").</summary>
        public const byte ZipSecondByte = 0x4B;

        /// <summary>The gender text of Male in the preview.</summary>
        public const string GenderMale = "M";

        /// <summary>The gender text of Female in the preview.</summary>
        public const string GenderFemale = "F";

        /// <summary>The gender text of Others in the preview.</summary>
        public const string GenderOthers = "O";

        /// <summary>The header of each column of the template, in order; a * marks a required column. An upload must have these headers in this order (case and spaces are ignored).</summary>
        public static readonly IReadOnlyList<string> Headers =
        [
            "First Name *", "Last Name *", "Gender * (M/F/O)", "Email *", "Date of Birth * (mm/dd/yyyy)", "Phone Number * (numbers only)",
            "Join Date (mm/dd/yyyy)", "Physical Address 1", "Physical Address 2", "Physical City", "Physical State (e.g. NY)", "Physical Zip Code",
            "Home Number", "Work Number", "Education Level", "College Attended", "High School Attended", "Occupation", "Interests"
        ];

        /// <summary>The 1-based numbers of the date columns of the template (Date of Birth, Join Date).</summary>
        public static readonly IReadOnlyList<int> DateColumns = [5, 7];

        /// <summary>The column widths of the template in characters, in the order of <see cref="Headers"/>.</summary>
        public static readonly IReadOnlyList<double> ColumnWidths = [16, 16, 18, 30, 26, 28, 22, 28, 28, 18, 22, 18, 16, 16, 20, 22, 24, 20, 30];
    }

    /// <summary>
    /// Limits of Donor's own events (PHASE.md 2.2, the EMS editor limits now on the server): the columns of Donor.Event (EventName nvarchar(50),
    /// Description nvarchar(500), Location nvarchar(50), TargetAmount decimal(18,2)) and Donor.EventItem (ItemName nvarchar(50), Purpose
    /// nvarchar(500)), the status list (EMS.Status 1 Planning, 2 Active, 3 Completed, 4 Suspended), the item and image counts. The validators,
    /// the repository (parameter sizes) and the frontend form read these values.
    /// </summary>
    public static class EventLimits
    {
        /// <summary>The longest event name (EMS editor maxlength 50).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest description (EMS editor maxlength 500).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The longest location (EMS editor maxlength 50).</summary>
        public const int LocationMaxLength = 50;

        /// <summary>The highest target amount (EMS editor: 9 digits and two decimals).</summary>
        public const decimal TargetMax = 999_999_999.99m;

        /// <summary>The number of decimals of a money amount.</summary>
        public const int MoneyDecimals = 2;

        /// <summary>The lowest status: 1 Planning.</summary>
        public const int StatusMin = 1;

        /// <summary>The highest status: 4 Suspended.</summary>
        public const int StatusMax = 4;

        /// <summary>The most items of one event.</summary>
        public const int ItemsMax = 50;

        /// <summary>The longest item name (EMS item form maxlength 50).</summary>
        public const int ItemNameMaxLength = 50;

        /// <summary>The lowest required quantity of an item.</summary>
        public const int QuantityMin = 1;

        /// <summary>The highest required quantity of an item (EMS item form: 5 digits).</summary>
        public const int QuantityMax = 99_999;

        /// <summary>The longest purpose of an item (Donor.EventItem.Purpose nvarchar(500)).</summary>
        public const int PurposeMaxLength = 500;

        /// <summary>The most images of one event (checked again by the procedure).</summary>
        public const int ImagesMax = 5;

        /// <summary>The size of the stored image file name (Donor.EventImage.FileName varchar(100)).</summary>
        public const int ImageFileNameLength = 100;
    }

    /// <summary>
    /// Limits of the charitable organisation donation categories (legacy table Donor.OrgDonationPurposeCategory, CategoryName nvarchar(100) since 051; the
    /// legacy form maxlength 100). The global category of every organisation has OrgId -1.
    /// </summary>
    public static class CategoryLimits
    {
        /// <summary>The longest category name.</summary>
        public const int NameMaxLength = 100;
    }

    /// <summary>
    /// Limits of the in-hand donations and the donation lists (PHASE.md 2.2; legacy form rules of Inhands.cshtml and ChequeRejectStatus.js, now
    /// checked on the server, defect 27). Columns: Donor.Ref_InHandCashDetails.Amount / Ref_InHandChequeDetails.ChequeAmount /
    /// Ref_InKindOrGiftDetails.EstimatedAmount decimal(18,2), GiftType nvarchar(100), ChequeNumber / AccountNumber varchar(30), Reason nvarchar(500),
    /// Donor.InKindOrCashInHand.Description nvarchar(1000) (the form takes 500; the free texts are nvarchar since 051).
    /// </summary>
    public static class DonationLimits
    {
        /// <summary>The smallest cash or cheque amount (legacy "Please enter minimum amount of $1.").</summary>
        public const decimal AmountMin = 1m;

        /// <summary>The smallest gift estimate (a gift may be worth $0, legacy).</summary>
        public const decimal EstimateMin = 0m;

        /// <summary>The largest amount or estimate (legacy: at most 8 digits before the point).</summary>
        public const decimal AmountMax = 99_999_999.99m;

        /// <summary>The decimals of an amount.</summary>
        public const int MoneyDecimals = 2;

        /// <summary>The smallest gift or item quantity.</summary>
        public const int QuantityMin = 1;

        /// <summary>The largest gift or item quantity (PHASE.md 2.2).</summary>
        public const int QuantityMax = 9_999;

        /// <summary>The most item lines of one in-kind gift (as EventLimits.ItemsMax, the most items an event has).</summary>
        public const int LinesMax = 50;

        /// <summary>The longest free-text gift type (Ref_InKindOrGiftDetails.GiftType nvarchar(100)).</summary>
        public const int GiftTypeMaxLength = 100;

        /// <summary>The cheque number: 1 to 20 digits (legacy form).</summary>
        public const string ChequeNumberPattern = @"^\d{1,20}$";

        /// <summary>The account number: 1 to 17 digits (legacy form).</summary>
        public const string AccountNumberPattern = @"^\d{1,17}$";

        /// <summary>The column length of the cheque and account numbers (varchar(30)).</summary>
        public const int ChequeColumnLength = 30;

        /// <summary>The longest description of an in-hand donation (the legacy form).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The column length of the description (Donor.InKindOrCashInHand.Description nvarchar(1000)).</summary>
        public const int DescriptionColumnLength = 1000;

        /// <summary>The longest reason of a rejected cheque (Ref_InHandChequeDetails.Reason nvarchar(500)).</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>Donor type Individual.</summary>
        public const int DonorTypeIndividual = 1;

        /// <summary>Donor type Group.</summary>
        public const int DonorTypeGroup = 2;

        /// <summary>Donation type Cash.</summary>
        public const int DonationTypeCash = 1;

        /// <summary>Donation type Gift.</summary>
        public const int DonationTypeGift = 2;

        /// <summary>Donation type Check (cheque).</summary>
        public const int DonationTypeCheque = 3;
    }

    /// <summary>
    /// Limits of the pledges (Donor phase 2 slice C, PHASE.md 2.2): the donor's item pledges and the Admin's confirmation. Quantities, money and
    /// line counts reuse DonationLimits.
    /// </summary>
    public static class PledgeLimits
    {
        /// <summary>The smallest pledged quantity of a save line: 0 removes the open pledge of the item (PHASE.md 1.1, defect 12).</summary>
        public const int PledgeQuantityMin = 0;

        /// <summary>A row of the lists that is an item pledge (Donor.Commitments).</summary>
        public const int KindItem = 1;

        /// <summary>A row of the lists that is a money pledge (Donor.Donations, frequency 2).</summary>
        public const int KindMoney = 2;
    }

    /// <summary>
    /// Limits of Make Donation (Donor phase 3 slice A, PHASE.md 1.1 Q8, Q12 and the range cap): amounts, frequencies, the instalment dates and the
    /// prayer intention. Columns: Donor.Donations.Amount decimal(18,2) and dbo.RecurringTransactions.Amount decimal(8,2) (so at most 999,999.99),
    /// dbo.RecurringTransactions.RecurringDays char(7), Donor.Prayers.PrayerIntention nvarchar(250) (the form takes 200).
    /// </summary>
    public static class GivingLimits
    {
        /// <summary>The smallest amount (the legacy tested only "above 0": 58 rows below $1.00).</summary>
        public const decimal AmountMin = 1m;

        /// <summary>The largest amount (dbo.RecurringTransactions.Amount decimal(8,2), the legacy parameter DECIMAL(8,2)).</summary>
        public const decimal AmountMax = 999_999.99m;

        /// <summary>Frequency One Time (Immediate): charged at once.</summary>
        public const int FrequencyOneTime = 1;

        /// <summary>Frequency One Time (Schedule): one instalment on the chosen date (a money pledge).</summary>
        public const int FrequencyScheduled = 2;

        /// <summary>Frequency Weekly: the chosen weekdays of every week of the range.</summary>
        public const int FrequencyWeekly = 3;

        /// <summary>Frequency Monthly: the chosen day of every month of the range.</summary>
        public const int FrequencyMonthly = 4;

        /// <summary>Frequency Annually: the chosen day of the month of Effective From in every year of the range.</summary>
        public const int FrequencyAnnual = 5;

        /// <summary>The first day a monthly or annual instalment can fall on.</summary>
        public const int DayOfMonthMin = 1;

        /// <summary>The last day a monthly or annual instalment can fall on (the legacy select, so every month has it).</summary>
        public const int DayOfMonthMax = 28;

        /// <summary>The length of the weekday mask: one '0' or '1' per day, Monday first.</summary>
        public const int RecurringDaysLength = 7;

        /// <summary>The weekday mask: seven characters, each '0' or '1'.</summary>
        public const string RecurringDaysPattern = "^[01]{7}$";

        /// <summary>The shortest weekly range: Authorized Until at least 6 days after Effective From (legacy).</summary>
        public const int WeeklyMinDays = 6;

        /// <summary>The shortest monthly range: Authorized Until at least 1 month after Effective From (legacy).</summary>
        public const int MonthlyMinMonths = 1;

        /// <summary>The shortest annual range: Authorized Until at least 1 year after Effective From (legacy).</summary>
        public const int AnnualMinYears = 1;

        /// <summary>The longest range: Authorized Until at most 5 years after Effective From (PHASE.md 1.1, not in the legacy).</summary>
        public const int RangeMaxYears = 5;

        /// <summary>The longest prayer intention (the legacy text area).</summary>
        public const int PrayerIntentionMaxLength = 200;

        /// <summary>The longest Stop Recurring comment (the legacy text area; the column dbo.RecurringTransactions.RecurringStopedPurpose is varchar(350)).</summary>
        public const int StopCommentsMaxLength = 200;

        /// <summary>The first donation type of the My Giving filter (1 cash; then 2 gift, 3 check, 4 credit card).</summary>
        public const int DonationTypeMin = 1;

        /// <summary>The last donation type of the My Giving filter (5 eCheck).</summary>
        public const int DonationTypeMax = 5;

        /// <summary>The My Giving status Processing (online New, Processing, Pending; cheque submitted).</summary>
        public const int StatusGroupProcessing = 1;

        /// <summary>The My Giving status Cancelled (online Rejected, Cancelled, Reversal, Disputed; cheque rejected); Funded (2) lies between.</summary>
        public const int StatusGroupCancelled = 3;

        /// <summary>The Failed Donations tab Online Donations.</summary>
        public const int FailedListOnline = 1;

        /// <summary>The Failed Donations tab In-Hand Checks.</summary>
        public const int FailedListCheque = 2;
    }

    /// <summary>
    /// Limits of My Wishlist Pay (PHASE.md 1.1 Q10): the rows of one payment. The amount of a row follows GivingLimits (1.00 to 999,999.99, two
    /// decimals).
    /// </summary>
    public static class WishlistLimits
    {
        /// <summary>The fewest rows of a payment.</summary>
        public const int PayLinesMin = 1;

        /// <summary>The most rows of a payment (each is charged one after another; the legacy grid had no limit).</summary>
        public const int PayLinesMax = 50;
    }

    /// <summary>
    /// Limits of the payment model (script 019): the provider reference, the failed reason, the callback statuses and the callback request.
    /// </summary>
    public static class PaymentLimits
    {
        /// <summary>The longest provider reference (Donor.Donations.ProviderReference varchar(100)).</summary>
        public const int ProviderReferenceMaxLength = 100;

        /// <summary>The longest failed reason (Donor.Donations.FailedReason nvarchar(250)).</summary>
        public const int FailedReasonMaxLength = 250;

        /// <summary>The largest webhook body accepted (64 KB); a larger body is refused before it is read.</summary>
        public const int WebhookBodyMaxBytes = 65_536;

        /// <summary>The shortest webhook path key accepted (PaymentGateway:WebhookPathKey); a shorter or empty key refuses every webhook.</summary>
        public const int WebhookPathKeyMinLength = 32;

        /// <summary>The status every new donation and instalment starts with (Pending, Donor.PaymentStatus 7).</summary>
        public const int StatusPending = 7;

        /// <summary>The longest OrgKey MattMoney issues (Donor.usp_PaymentProvider_Manage @OrgKey nvarchar(200); MattMoney's are 43 characters).</summary>
        public const int OrgKeyMaxLength = 200;

        /// <summary>The longest AppKey MattMoney accepts (its partner API: AppKey max 64).</summary>
        public const int AppKeyMaxLength = 64;

        /// <summary>The longest OrgKey encryption passphrase (@EncryptionKey nvarchar(128)).</summary>
        public const int EncryptionKeyMaxLength = 128;

        /// <summary>MattMoney's statusCode of an approved call.</summary>
        public const int ResultCodeApproved = 0;

        /// <summary>MattMoney's statusCode of a declined call.</summary>
        public const int ResultCodeDeclined = 1;

        /// <summary>MattMoney's statusCode of a call that could not be processed.</summary>
        public const int ResultCodeError = 2;

        /// <summary>The longest MattMoney statusMessage stored with a void or refund (Donor.PaymentRefund.StatusMessage nvarchar(250)).</summary>
        public const int StatusMessageMaxLength = 250;

        /// <summary>The prefix of our reference sent as Custom1 of a sale (DON-{DonationId}).</summary>
        public const string ReferencePrefix = "DON-";

        /// <summary>The method type of a card (Donor.PaymentMethod.MethodType 1).</summary>
        public const int MethodCard = 1;

        /// <summary>The method type of a bank account, eCheck (MethodType 2).</summary>
        public const int MethodECheck = 2;

        /// <summary>The card type of American Express (MattMoney CardType 1: 15 digits, 34 or 37).</summary>
        public const int CardAmex = 1;

        /// <summary>The card type of Discover (CardType 2: 16 digits, 6011, 65 or 644 to 649).</summary>
        public const int CardDiscover = 2;

        /// <summary>The card type of MasterCard (CardType 3: 16 digits, 51 to 55 or 2221 to 2720).</summary>
        public const int CardMasterCard = 3;

        /// <summary>The card type of Visa (CardType 4: 16 digits, 4).</summary>
        public const int CardVisa = 4;

        /// <summary>The length of an American Express number.</summary>
        public const int CardNumberAmexLength = 15;

        /// <summary>The length of a Discover, MasterCard or Visa number.</summary>
        public const int CardNumberLength = 16;

        /// <summary>The shortest CVV.</summary>
        public const int CvvMinLength = 3;

        /// <summary>The longest CVV.</summary>
        public const int CvvMaxLength = 4;

        /// <summary>The length of a routing number.</summary>
        public const int RoutingNumberLength = 9;

        /// <summary>The shortest bank account number.</summary>
        public const int AccountNumberMinLength = 7;

        /// <summary>The longest bank account number.</summary>
        public const int AccountNumberMaxLength = 17;

        /// <summary>The bank holder type Personal (MattMoney ACHAccountHolderType 0).</summary>
        public const int AchHolderPersonal = 0;

        /// <summary>The bank holder type Business (ACHAccountHolderType 1).</summary>
        public const int AchHolderBusiness = 1;

        /// <summary>The bank account type sent to MattMoney: 0 Checking (MattMoney's own form offers Checking only).</summary>
        public const int AchTypeChecking = 0;

        /// <summary>The longest holder first or last name (Donor.PaymentMethod nvarchar(32), MattMoney max 32).</summary>
        public const int HolderNameMaxLength = 32;

        /// <summary>The longest MattMoney account token (Donor.PaymentMethod.Token / TokenSf varchar(25), MattMoney max 25).</summary>
        public const int TokenMaxLength = 25;

        /// <summary>The number of digits kept of a card or account number (Donor.PaymentMethod.Last4 char(4)).</summary>
        public const int Last4Length = 4;

        /// <summary>The latest expiry year accepted (MattMoney accepts 2000 to 2099).</summary>
        public const int ExpirationYearMax = 2099;

        /// <summary>The highest month number.</summary>
        public const int MonthMax = 12;

        /// <summary>The kind of a void (Donor.PaymentRefund.Kind 1).</summary>
        public const int ReversalVoid = 1;

        /// <summary>The kind of a refund (Kind 2).</summary>
        public const int ReversalRefund = 2;

        /// <summary>
        /// The minutes an unanswered claim of a void or refund keeps the donation locked (script 068): far above MattMoney:TimeoutSeconds, so a
        /// call still running is never overtaken; after it the Admin may try again and MattMoney refuses a second reversal of the same sale.
        /// </summary>
        public const int ReversalClaimExpiryMinutes = 10;

        /// <summary>The kind of a webhook reference that is the sale itself (Donor.usp_Payment_Manage ActionId 4, Kind 0).</summary>
        public const int ReferenceSale = 0;
    }

    /// <summary>
    /// Limits of the donor event list and Event Settings (script 024).
    /// </summary>
    public static class EventDonorLimits
    {
        /// <summary>The lowest shown status a donor can filter on (1 Planning).</summary>
        public const int StatusFilterMin = 1;

        /// <summary>The highest shown status a donor can filter on (3 Completed; 4 Suspended is never listed).</summary>
        public const int StatusFilterMax = 3;

        /// <summary>The fewest rows of an Event Settings save.</summary>
        public const int SettingsMin = 1;

        /// <summary>The most rows of an Event Settings save (one page of the list at the largest page size).</summary>
        public const int SettingsMax = 100;
    }

    /// <summary>
    /// Limits and codes of event sharing (script 026; PHASE.md 1.1 Q1, Q5, Q11).
    /// </summary>
    public static class EventShareLimits
    {
        /// <summary>The random bytes of a share token (from a cryptographic generator; 43 URL-safe Base64 characters).</summary>
        public const int TokenByteLength = 32;

        /// <summary>The longest token a resolve or an accept takes; anything longer cannot be a link of this service.</summary>
        public const int TokenMaxLength = 64;

        /// <summary>The length of the SHA-256 hash of a token as hexadecimal text.</summary>
        public const int TokenHashLength = 64;

        /// <summary>The Facebook channel (legacy Sharedthrough 1).</summary>
        public const int ChannelFacebook = 1;

        /// <summary>The Twitter channel (legacy Sharedthrough 2).</summary>
        public const int ChannelTwitter = 2;

        /// <summary>The e-mail channel (legacy Sharedthrough 3).</summary>
        public const int ChannelEmail = 3;

        /// <summary>The fewest addresses of an e-mail share.</summary>
        public const int EmailsMin = 1;

        /// <summary>The most addresses of an e-mail share.</summary>
        public const int EmailsMax = 10;

        /// <summary>The longest content of an e-mail share (the legacy field).</summary>
        public const int ContentMaxLength = 100;

        /// <summary>The fewest groups of a group share.</summary>
        public const int GroupsMin = 1;

        /// <summary>The most groups of a group share.</summary>
        public const int GroupsMax = 50;

        /// <summary>The longest description of a group share (Donor.EventsSharedViaGroup.Description nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;
    }

    /// <summary>
    /// Limits of donor feedback and the Admin's replies (script 028; PHASE.md 1.1 "Feedback (G7)"): the legacy browser limits (the columns
    /// Donor.Feedback.FeedBack and Response are nvarchar(2000) since 051) and the feedback types.
    /// </summary>
    public static class FeedbackLimits
    {
        /// <summary>The longest feedback text (the legacy 500-character counter).</summary>
        public const int TextMaxLength = 500;

        /// <summary>The longest reply (the legacy 500-character counter).</summary>
        public const int ReplyMaxLength = 500;

        /// <summary>The first feedback type (1 Appreciation).</summary>
        public const int TypeMin = 1;

        /// <summary>The last feedback type (3 Positive Notes).</summary>
        public const int TypeMax = 3;
    }

    /// <summary>
    /// Limits and codes of the surveys (scripts 029 to 032; PHASE.md 1.1 "Builder limits", "Answering", API-CONTRACT.md slices B and C): the
    /// columns of the reused legacy tables (Survey.SurveyDetails.SurveyTitle nvarchar(100), Survey.DonorAnsweredDetails.Answer nvarchar(100), since 051), the
    /// legacy editor (200-character questions, 2 to 4 options of at most 100 characters) and the server caps.
    /// </summary>
    public static class SurveyLimits
    {
        /// <summary>The longest survey title (Survey.SurveyDetails.SurveyTitle nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The fewest questions of a survey.</summary>
        public const int QuestionsMin = 1;

        /// <summary>The most questions of a survey (a server cap; the legacy had none).</summary>
        public const int QuestionsMax = 50;

        /// <summary>The longest question (the legacy Admin editor; Survey.QuestionDetails.Question is nvarchar(250)).</summary>
        public const int QuestionMaxLength = 200;

        /// <summary>The question type Textbox.</summary>
        public const int TypeTextbox = 1;

        /// <summary>The question type Single Choice.</summary>
        public const int TypeSingleChoice = 2;

        /// <summary>The question type Multiple Choice.</summary>
        public const int TypeMultipleChoice = 3;

        /// <summary>The fewest options of a choice question (the two required inputs of the legacy editor).</summary>
        public const int OptionsMin = 2;

        /// <summary>The most options of a choice question (the four inputs of the legacy editor).</summary>
        public const int OptionsMax = 4;

        /// <summary>The longest option (the legacy maxlength; Donor.SurveyOption.OptionText nvarchar(100)).</summary>
        public const int OptionMaxLength = 100;

        /// <summary>The longest stored image name (Survey.SurveyDetails.ImageName varchar(100)).</summary>
        public const int ImageNameMaxLength = 100;

        /// <summary>The longest text answer (the legacy maxlength; Survey.DonorAnsweredDetails.Answer nvarchar(100)).</summary>
        public const int AnswerMaxLength = 100;

        /// <summary>The most respondents of an Excel export.</summary>
        public const int ExportMaxRows = 10000;

        /// <summary>The most donors of one survey share.</summary>
        public const int ShareDonorsMax = 100;

        /// <summary>The most groups of one survey share.</summary>
        public const int ShareGroupsMax = 50;

        /// <summary>The file name of the survey report export.</summary>
        public const string ExportFileName = "SurveyReport.xlsx";

        /// <summary>The media type of the survey report export (an Office Open XML workbook).</summary>
        public const string ExportContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    }

    /// <summary>
    /// Limits, codes, sort lists and export names of the Admin reports (scripts 034 to 037; PHASE.md 1.1 "Export and Print", API-CONTRACT.md of
    /// phase 6): the export cap, the tabs, the donor status, the range bounds, the sortBy values each list takes and the legacy export titles.
    /// </summary>
    public static class ReportLimits
    {
        /// <summary>The most rows of an Excel export (more answers 422).</summary>
        public const int ExportMaxRows = 10000;

        /// <summary>The media type of every report export (an Office Open XML workbook).</summary>
        public const string ExportContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>The date format of the export cells (the legacy US dates).</summary>
        public const string DateFormat = "MM/dd/yyyy";

        /// <summary>The tab Cash / Online Transfers (legacy FilterId 1).</summary>
        public const int KindCash = 1;

        /// <summary>The tab Gifts (legacy FilterId 2).</summary>
        public const int KindGift = 2;

        /// <summary>The donor status Active (membership not deleted).</summary>
        public const int DonorStatusActive = 0;

        /// <summary>The donor status Inactive (membership deleted).</summary>
        public const int DonorStatusInactive = 1;

        /// <summary>The largest Donor's Association filter in whole years.</summary>
        public const int AssociationYearsMax = 100;

        /// <summary>The Failed Donations tab Online Donations.</summary>
        public const int ListOnline = 1;

        /// <summary>The Failed Donations tab Check Donations.</summary>
        public const int ListCheque = 2;

        /// <summary>The sortBy values of the Donor List (name is the default).</summary>
        public static readonly IReadOnlyList<string> DonorListSorts = ["name", "joined", "events", "amount"];

        /// <summary>The sortBy values of the Top Donor List (name is the default).</summary>
        public static readonly IReadOnlyList<string> TopDonorSorts = ["name", "funds", "gifts"];

        /// <summary>The sortBy values of Donation By Family (member is the default).</summary>
        public static readonly IReadOnlyList<string> FamilySorts = ["member", "date", "amount"];

        /// <summary>The sortBy values of Donation By Individuals (event is the default).</summary>
        public static readonly IReadOnlyList<string> IndividualSorts = ["event", "date", "amount"];

        /// <summary>The sortBy values of the Failed Donations report (date, newest first, is the default).</summary>
        public static readonly IReadOnlyList<string> FailedSorts = ["date", "donor", "amount"];

        /// <summary>The sortBy values of the Donor Groups report (name is the default; Family groups always first).</summary>
        public static readonly IReadOnlyList<string> GroupSorts = ["name", "active", "inactive"];

        /// <summary>The names of the shown event statuses 1 to 4, in order (the Event Status filter of an export).</summary>
        public static readonly IReadOnlyList<string> EventStatusNames = ["Planning", "Active", "Completed", "Suspended"];

        /// <summary>The file name of the Donor List export.</summary>
        public const string DonorListFileName = "DonorList.xlsx";

        /// <summary>The file name of the Top Donor List export.</summary>
        public const string TopDonorFileName = "TopDonorList.xlsx";

        /// <summary>The file name of the Event Based Donation export.</summary>
        public const string EventBasedFileName = "EventDonations.xlsx";

        /// <summary>The file name of the Organization Based Donation export.</summary>
        public const string OrganizationBasedFileName = "OrganizationDonation.xlsx";

        /// <summary>The file name of the Donation By Family export.</summary>
        public const string FamilyFileName = "FamilyDonation.xlsx";

        /// <summary>The file name of the Donation By Individuals export.</summary>
        public const string IndividualFileName = "IndividualDonation.xlsx";

        /// <summary>The file name of the Failed Donations export.</summary>
        public const string FailedFileName = "FailedDonations.xlsx";

        /// <summary>The file name of the Donor Groups export.</summary>
        public const string GroupFileName = "DonorGroups.xlsx";
    }
}
