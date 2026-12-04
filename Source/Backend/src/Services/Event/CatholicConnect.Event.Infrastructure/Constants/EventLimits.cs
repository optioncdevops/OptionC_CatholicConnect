namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the event forms and files. The lengths equal the column types of dbo.Event, Event.EventDetail and Event.EventImage (scripts 082 and 083); the
    /// validators are authoritative and the frontend schemas mirror these values.
    /// </summary>
    public static class EventLimits
    {
        /// <summary>The longest event name (dbo.Event.Name nvarchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The characters an event name may hold: anything except the markup characters &lt; and &gt; (an assumption of the design).</summary>
        public const string NamePattern = @"^[^<>]*$";

        /// <summary>The longest description (dbo.Event.Description nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The smallest number of participants.</summary>
        public const int ParticipantsMin = 1;

        /// <summary>The largest number of participants (legacy: numbers only, 5 digits).</summary>
        public const int ParticipantsMax = 99999;

        /// <summary>The longest tags text (Event.EventDetail.Tags nvarchar(200)).</summary>
        public const int TagsMaxLength = 200;

        /// <summary>The longest greeting (Event.EventDetail.Greeting1 and Greeting2 nvarchar(200)).</summary>
        public const int GreetingMaxLength = 200;

        /// <summary>The longest time zone name (dbo.Event.TimeZoneId nvarchar(50)).</summary>
        public const int TimeZoneMaxLength = 50;

        /// <summary>The length of a currency code (ISO 4217, char(3)).</summary>
        public const int CurrencyCodeLength = 3;

        /// <summary>The format of a date on the wire.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The format of a time on the wire.</summary>
        public const string TimeFormat = "HH:mm";

        /// <summary>The format of a date and a time joined by a space, as the repository passes them on.</summary>
        public const string DateTimeFormat = "yyyy-MM-dd HH:mm";

        /// <summary>The list tab All.</summary>
        public const int TabAll = 0;

        /// <summary>The list tab Past.</summary>
        public const int TabPast = 3;

        /// <summary>The list tab Archived (the last one): the events that were archived.</summary>
        public const int TabArchived = 4;

        /// <summary>The highest mode of an event (0 Offline, 1 Online).</summary>
        public const int ModeOfEventMax = 1;

        /// <summary>The mode value of an online event (it needs a meeting link and has no physical location).</summary>
        public const int ModeOnline = 1;

        /// <summary>The longest meeting link (Event.EventDetail.MeetingLink nvarchar(500), script 650).</summary>
        public const int MeetingLinkMaxLength = 500;

        /// <summary>The most images an event may have (the procedure answers -8 beyond it).</summary>
        public const int ImagesMax = 10;

        /// <summary>The longest server-chosen file name stored (Event.EventImage.FileName nvarchar(255)).</summary>
        public const int StoredFileNameMaxLength = 255;

        /// <summary>The largest cover image in bytes (2 MB, the Parish banner limit).</summary>
        public const long ImageMaxBytes = 2 * 1024 * 1024;

        /// <summary>The largest organizer logo in bytes (1 MB, the Parish logo limit).</summary>
        public const long LogoMaxBytes = 1024 * 1024;

        /// <summary>The longest file name the client may declare (legacy: 100).</summary>
        public const int FileNameMaxLength = 100;

        /// <summary>The number of leading bytes read to recognise an image.</summary>
        public const int ImageSignatureLength = 6;

        /// <summary>The extension of a PNG image.</summary>
        public const string PngExtension = ".png";

        /// <summary>The extension of a JPEG image.</summary>
        public const string JpgExtension = ".jpg";

        /// <summary>The other extension of a JPEG image.</summary>
        public const string JpegExtension = ".jpeg";

        /// <summary>The first bytes of every PNG file.</summary>
        public static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47];

        /// <summary>The first bytes of every JPEG file.</summary>
        public static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];

        /// <summary>The extension of a GIF image.</summary>
        public const string GifExtension = ".gif";

        /// <summary>The first bytes of a GIF87a file.</summary>
        public static readonly byte[] Gif87aSignature = [0x47, 0x49, 0x46, 0x38, 0x37, 0x61];

        /// <summary>The first bytes of a GIF89a file.</summary>
        public static readonly byte[] Gif89aSignature = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61];
    }

    /// <summary>
    /// Limits of the organization profile form. The lengths equal the column types of Event.OrganizationProfile (script 084).
    /// </summary>
    public static class OrganizationProfileLimits
    {
        /// <summary>The longest organization name (nvarchar(250)).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The longest address line (nvarchar(100)).</summary>
        public const int AddressMaxLength = 100;

        /// <summary>The longest city (nvarchar(50)).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip code (nvarchar(10)).</summary>
        public const int ZipMaxLength = 10;

        /// <summary>The shortest address line 1 when one is given (a single character is not an address).</summary>
        public const int AddressMinLength = 3;

        /// <summary>The shortest city when one is given.</summary>
        public const int CityMinLength = 2;

        /// <summary>A city is letters, spaces, apostrophes, hyphens and dots (a digit or another symbol is refused).</summary>
        public const string CityPattern = @"^[\p{L}\p{M} '\-\.]+$";

        /// <summary>An address line 1 holds at least one letter (for example 123 Main Street).</summary>
        public const string AddressPattern = @"\p{L}";

        /// <summary>The longest phone number as typed (nvarchar(20), script 129); the phone rule is the one of the contact directory (ContactLimits): the same length, characters and 10 to 15 digits.</summary>
        public const int PhoneMaxLength = ContactLimits.PhoneMaxLength;

        /// <summary>The longest e-mail address, web address or social link (nvarchar(255)).</summary>
        public const int LinkMaxLength = 255;
    }

    /// <summary>
    /// Limits of the speaker form. The lengths equal the column types of Event.Speaker (script 085); the names and the e-mail are as long as the columns of
    /// dbo.UserDetails so the copy of an existing user always fits (decision P3-3). A logo follows the organizer logo rules (EventLimits.LogoMaxBytes).
    /// </summary>
    public static class SpeakerLimits
    {
        /// <summary>The longest first or last name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The characters a typed first or last name may hold: letters, spaces, apostrophes, hyphens and periods (legacy: letters only).</summary>
        public const string NamePattern = @"^[\p{L}\p{M} '\-\.]+$";

        /// <summary>The longest e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest job title (nvarchar(250), legacy 250).</summary>
        public const int JobTitleMaxLength = 250;

        /// <summary>The longest organization (nvarchar(100)).</summary>
        public const int OrganizationMaxLength = 100;

        /// <summary>The longest profile text (nvarchar(500), legacy 500).</summary>
        public const int ProfileMaxLength = 500;
    }

    /// <summary>
    /// Limits of the sponsor form. The lengths equal the column types of Event.Sponsor (script 086); the ranges are the legacy field sizes (decision P3-4).
    /// </summary>
    public static class SponsorLimits
    {
        /// <summary>The longest sponsor name (nvarchar(100), legacy 100).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The characters a sponsor name may hold: anything except the markup characters &lt; and &gt;.</summary>
        public const string NamePattern = @"^[^<>]*$";

        /// <summary>The type of sponsorship Title Sponsor.</summary>
        public const int SponsorshipTitle = 1;

        /// <summary>The type of sponsorship Associate Sponsor (the last one).</summary>
        public const int SponsorshipAssociate = 2;

        /// <summary>The type of donation Amount.</summary>
        public const int DonationAmount = 1;

        /// <summary>The type of donation In Kind Gifts.</summary>
        public const int DonationInKind = 2;

        /// <summary>The largest amount (legacy: 10 characters of a currency text, 9,999,999.99).</summary>
        public const decimal AmountMax = 9999999.99m;

        /// <summary>The longest item name (nvarchar(150), legacy 150).</summary>
        public const int ItemNameMaxLength = 150;

        /// <summary>The smallest item count.</summary>
        public const int ItemCountMin = 1;

        /// <summary>The largest item count (legacy: 8 digits).</summary>
        public const int ItemCountMax = 99999999;
    }

    /// <summary>
    /// Limits of the photo gallery upload (decision P3-6). The stored file name is EventLimits.StoredFileNameMaxLength; the type check is the one of the cover images.
    /// </summary>
    public static class PhotoGalleryLimits
    {
        /// <summary>The most photos one upload may carry.</summary>
        public const int FilesPerUploadMax = 10;

        /// <summary>The largest photo in bytes (5 MB).</summary>
        public const long PhotoMaxBytes = 5 * 1024 * 1024;

        /// <summary>The largest upload in bytes, all files together (9 MB: the gateway accepts a request body of at most 10 MB).</summary>
        public const long UploadMaxBytes = 9 * 1024 * 1024;

        /// <summary>The most photos an event may have (the procedure answers -8 beyond it).</summary>
        public const int PhotosPerEventMax = 200;
    }

    /// <summary>
    /// Limits of the ticket form. The sizes equal the columns of Event.Ticket (script 088); the ranges are the legacy field sizes (decisions P4-1 to P4-5).
    /// </summary>
    public static class TicketLimits
    {
        /// <summary>The largest price of a paid ticket.</summary>
        public const decimal PriceMax = 999999.99m;

        /// <summary>The largest available quantity (legacy: 5 digits; 0 = unlimited).</summary>
        public const int QuantityMax = 99999;

        /// <summary>The longest ticket name (the name of its ticket type row, nvarchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest description (nvarchar(500), legacy 500).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The fewest tickets of one order.</summary>
        public const int PerOrderMin = 1;

        /// <summary>The most tickets of one order (the legacy built a dropdown of every number from the minimum to the maximum).</summary>
        public const int PerOrderMax = 100;

        /// <summary>The most live tickets an event may have (the procedure answers -8 beyond it).</summary>
        public const int TicketsPerEventMax = 50;
    }

    /// <summary>
    /// Limits of the discount form and the price preview. The sizes equal the columns of Event.Discount (script 089); the offer types and the "applies to" values are
    /// the fixed legacy lists (decisions P4-7 to P4-12).
    /// </summary>
    public static class DiscountLimits
    {
        /// <summary>The longest discount code (nvarchar(30), legacy 30).</summary>
        public const int CodeMaxLength = 30;

        /// <summary>The characters a discount code may hold: letters, digits, hyphens and underscores.</summary>
        public const string CodePattern = @"^[A-Za-z0-9_\-]+$";

        /// <summary>The offer type Buy X Get Y Free.</summary>
        public const int OfferBuyGet = 1;

        /// <summary>The offer type Reduction (a fixed amount per ticket).</summary>
        public const int OfferAmount = 2;

        /// <summary>The offer type Percentage (the last one).</summary>
        public const int OfferPercent = 3;

        /// <summary>The fewest tickets to buy or to get of an offer 1 discount.</summary>
        public const int BuyGetMin = 1;

        /// <summary>The most tickets to buy or to get of an offer 1 discount.</summary>
        public const int BuyGetMax = 99;

        /// <summary>The largest reduction.</summary>
        public const decimal AmountMax = 999999.99m;

        /// <summary>The largest percentage.</summary>
        public const decimal PercentMax = 100m;

        /// <summary>Applies to all the tickets.</summary>
        public const int AppliesAll = 1;

        /// <summary>Applies to specific ticket numbers ("1,2,5").</summary>
        public const int AppliesSpecific = 2;

        /// <summary>Applies to a range of ticket numbers ("1-10"; the last value).</summary>
        public const int AppliesRange = 3;

        /// <summary>The longest ticket numbers text (nvarchar(30), legacy 30).</summary>
        public const int TicketNumbersMaxLength = 30;

        /// <summary>The form of specific ticket numbers: numbers from 1 to 99999 (no leading zero) separated by commas.</summary>
        public const string TicketNumbersPattern = @"^[1-9]\d{0,4}(,[1-9]\d{0,4})*$";

        /// <summary>The form of a ticket range: two numbers from 1 to 99999 (no leading zero) separated by a hyphen.</summary>
        public const string TicketRangePattern = @"^[1-9]\d{0,4}-[1-9]\d{0,4}$";

        /// <summary>The largest usage limit.</summary>
        public const int UsageLimitMax = 99999;
    }

    /// <summary>
    /// Limits of the registration settings and the registration form. The sizes equal the columns of Event.RegistrationSetting, Event.RegistrationForm and
    /// Event.RegistrationQuestion (script 090; decisions P4-13 to P4-17).
    /// </summary>
    public static class RegistrationLimits
    {
        /// <summary>The most registrations (legacy: 5 digits; 0 = no limit).</summary>
        public const int MaxRegistrationsMax = 99999;

        /// <summary>The longest form title (nvarchar(100), legacy 100).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest form description (nvarchar(150), legacy 150).</summary>
        public const int DescriptionMaxLength = 150;

        /// <summary>The most questions of a form.</summary>
        public const int QuestionsMax = 30;

        /// <summary>The longest field name (nvarchar(100)).</summary>
        public const int LabelMaxLength = 100;

        /// <summary>The input type Text.</summary>
        public const int InputText = 1;

        /// <summary>The input type Radio Button.</summary>
        public const int InputRadio = 2;

        /// <summary>The input type Dropdown.</summary>
        public const int InputDropdown = 3;

        /// <summary>The input type Date.</summary>
        public const int InputDate = 4;

        /// <summary>The input type Email.</summary>
        public const int InputEmail = 5;

        /// <summary>The input type Phone.</summary>
        public const int InputPhone = 6;

        /// <summary>The input type Number (the last one).</summary>
        public const int InputNumber = 7;

        /// <summary>The labels of the fields every attendee already fills in (First Name, Last Name, Email): a question may not repeat them.</summary>
        public static readonly string[] BuiltInFieldLabels = ["First Name", "Last Name", "Email", "Email Address"];

        /// <summary>The longest input values text (nvarchar(1000)).</summary>
        public const int OptionsMaxLength = 1000;

        /// <summary>The fewest values of a radio button or dropdown.</summary>
        public const int OptionsMin = 2;

        /// <summary>The most values of a radio button or dropdown.</summary>
        public const int OptionsMax = 20;

        /// <summary>The longest single value of a radio button or dropdown.</summary>
        public const int OptionMaxLength = 50;

        /// <summary>The separator of the input values.</summary>
        public const char OptionSeparator = ',';
    }

    /// <summary>
    /// Limits of the invitation form. The sizes equal the columns of Event.Invitation and Event.InvitationRecipient (script 091; decisions P4-18 to P4-22).
    /// </summary>
    public static class InvitationLimits
    {
        /// <summary>The longest subject (nvarchar(150)).</summary>
        public const int SubjectMaxLength = 150;

        /// <summary>The longest message (nvarchar(2000)).</summary>
        public const int MessageMaxLength = 2000;

        /// <summary>The most recipients of one invitation.</summary>
        public const int RecipientsMax = 50;

        /// <summary>The longest e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The form of a recipient e-mail address (the legacy pattern of the page; it holds no comma, the separator of the procedure parameter).</summary>
        public const string EmailPattern = @"^[A-Za-z0-9._%+\-]+@([A-Za-z0-9\-]+\.)+[A-Za-z]{2,}$";

        /// <summary>The separator of the recipients passed to the procedure.</summary>
        public const string RecipientSeparator = ",";

        /// <summary>The recipient status Not Sent.</summary>
        public const int StatusNotSent = 1;

        /// <summary>The recipient status Sent.</summary>
        public const int StatusSent = 2;
    }

    /// <summary>
    /// Limits of the participant account. The sizes equal the columns of Event.Participant and Event.ParticipantCode (script 092; decisions P5-2 to P5-5).
    /// </summary>
    public static class ParticipantLimits
    {
        /// <summary>The characters a participant first, middle or last name may hold: letters, spaces, apostrophes, hyphens and periods (the rule of the speaker names).</summary>
        public const string NamePattern = @"^[\p{L}\p{M} '\-\.]+$";

        /// <summary>The longest first, middle or last name (nvarchar(50), legacy 50).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest phone number (nvarchar(20); the legacy mask held 14).</summary>
        public const int PhoneMaxLength = 20;

        /// <summary>The longest address line (nvarchar(100), legacy 100).</summary>
        public const int AddressMaxLength = 100;

        /// <summary>The longest city (nvarchar(50), legacy 50).</summary>
        public const int CityMaxLength = 50;

        /// <summary>The longest zip code (nvarchar(10), legacy 10).</summary>
        public const int ZipCodeMaxLength = 10;

        /// <summary>The lowest gender value (1 Male).</summary>
        public const int GenderMin = 1;

        /// <summary>The highest gender value (3 Other).</summary>
        public const int GenderMax = 3;

        /// <summary>The digits of an e-mail verification code (legacy 6).</summary>
        public const int CodeLength = 6;

        /// <summary>The number of characters of the image captcha of the sign-up.</summary>
        public const int CaptchaLength = 5;

        /// <summary>The characters the image captcha uses: no 0, 1, 5, B, D, G, I, O, Q, S, Z, which look like another character.</summary>
        public const string CaptchaCharacters = "2346789ACEFHJKLMNPRTUXY";

        /// <summary>The minutes an image captcha can be answered before it expires.</summary>
        public const int CaptchaLifetimeMinutes = 5;

        /// <summary>The captchas that can wait for an answer at the same time; past this the oldest is dropped, so the memory is bounded.</summary>
        public const int CaptchaMaxPending = 5000;

        /// <summary>The length of a captcha identifier (32 hexadecimal characters).</summary>
        public const int CaptchaIdLength = 32;

        /// <summary>The longest answer a sign-up form may send for the captcha.</summary>
        public const int CaptchaAnswerMaxLength = 10;

        /// <summary>The form of a verification code: six digits.</summary>
        public const string CodePattern = @"^\d{6}$";

        /// <summary>The minutes a verification code stays valid.</summary>
        public const int CodeMinutes = 15;

        /// <summary>The wrong tries a verification code allows before a new one is needed.</summary>
        public const int CodeMaxAttempts = 5;
    }

    /// <summary>
    /// Limits of a booking. The sizes equal the columns of Event.Booking, Event.BookingItem, Event.Attendee and Event.AttendeeAnswer (script 093; decisions P5-7 to P5-12).
    /// </summary>
    public static class BookingLimits
    {
        /// <summary>The characters an attendee first or last name may hold: letters, spaces, apostrophes, hyphens and periods (the rule of the speaker names).</summary>
        public const string NamePattern = @"^[\p{L}\p{M} '\-\.]+$";

        /// <summary>The most ticket lines of one booking (an event holds at most 50 tickets).</summary>
        public const int ItemsMax = 50;

        /// <summary>The fewest tickets of a line.</summary>
        public const int QuantityMin = 1;

        /// <summary>The most tickets of a line (the largest tickets per order).</summary>
        public const int QuantityMax = 100;

        /// <summary>The most attendees of one booking (one per ticket).</summary>
        public const int AttendeesMax = 100;

        /// <summary>The longest attendee first or last name (nvarchar(50)).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest attendee e-mail address (nvarchar(255)).</summary>
        public const int EmailMaxLength = 255;

        /// <summary>The longest answer (nvarchar(1000)).</summary>
        public const int AnswerMaxLength = 1000;

        /// <summary>The most answers of one attendee (a form holds at most 30 questions).</summary>
        public const int AnswersMax = 30;
    }
}
