namespace CatholicConnect.Event.Infrastructure.Models.Output.PublicEvent
{
    /// <summary>
    /// The columns every public event output shows (a card of find events, the event page): the narrowest base of PublicEventListResult and PublicEventResult.
    /// Dates and times are in the event's time zone (yyyy-MM-dd, HH:mm).
    /// </summary>
    public class PublicEventBaseResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mode of the event (0 in person, 1 online, 2 both).
        /// </summary>
        public int ModeOfEvent { get; set; }

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public string StartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start time.
        /// </summary>
        public string StartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end date.
        /// </summary>
        public string EndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the time zone of the event.
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the location.
        /// </summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the parish of the event.
        /// </summary>
        public string ParishName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A card of the public find-events list.
    /// </summary>
    public class PublicEventListResult: PublicEventBaseResult
    {
        /// <summary>
        /// Gets or sets the first image of the event (PublicEvent/GetEventFile kind Image), or null.
        /// </summary>
        public int? CoverImageId { get; set; }

        /// <summary>
        /// Gets or sets the encrypted token of the event that its public address carries (filled by the service, never by the database).
        /// </summary>
        public string LinkToken { get; set; } = string.Empty;
    }

    /// <summary>
    /// The public event page: the details, the registration status, the images, the speakers, the sponsors and the photos.
    /// </summary>
    public class PublicEventResult: PublicEventBaseResult
    {
        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the end time.
        /// </summary>
        public string EndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first greeting, or null.
        /// </summary>
        public string? Greeting1 { get; set; }

        /// <summary>
        /// Gets or sets the second greeting, or null.
        /// </summary>
        public string? Greeting2 { get; set; }

        /// <summary>
        /// Gets or sets the currency of the prices (ISO code).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event has an organizer logo.
        /// </summary>
        public bool HasOrganizerLogo { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed.
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether registration is open today (not Completed and today within the registration dates).
        /// </summary>
        public bool RegistrationOpen { get; set; }

        /// <summary>
        /// Gets or sets the first day of registration, or null.
        /// </summary>
        public DateTime? RegistrationStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of registration, or null.
        /// </summary>
        public DateTime? RegistrationEndDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the event raises funds (the portal shows Donate Now only then).
        /// </summary>
        public bool IsFundRaising { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donation module of the event is switched on (on when the event has no setting row).
        /// </summary>
        public bool DonationEnabled { get; set; }

        /// <summary>
        /// Gets or sets the images of the event in their order.
        /// </summary>
        public List<PublicImageResult> Images { get; set; } = [];

        /// <summary>
        /// Gets or sets the speakers (empty when the Speakers module is off).
        /// </summary>
        public List<PublicSpeakerResult> Speakers { get; set; } = [];

        /// <summary>
        /// Gets or sets the sponsors (empty when the Sponsors module is off).
        /// </summary>
        public List<PublicSponsorResult> Sponsors { get; set; } = [];

        /// <summary>
        /// Gets or sets the latest 50 photos (empty when the Photo Gallery module is off).
        /// </summary>
        public List<PublicImageResult> Photos { get; set; } = [];
    }

    /// <summary>
    /// An image or photo of a public event: the identifier for PublicEvent/GetEventFile.
    /// </summary>
    public class PublicImageResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the place of the image (0 for a photo).
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// A speaker of a public event (no e-mail address).
    /// </summary>
    public class PublicSpeakerResult
    {
        /// <summary>
        /// Gets or sets the speaker identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the job title, or null.
        /// </summary>
        public string? JobTitle { get; set; }

        /// <summary>
        /// Gets or sets the organization, or null.
        /// </summary>
        public string? Organization { get; set; }

        /// <summary>
        /// Gets or sets the profile, or null.
        /// </summary>
        public string? Profile { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the speaker has a logo.
        /// </summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// A sponsor of a public event (no amount).
    /// </summary>
    public class PublicSponsorResult
    {
        /// <summary>
        /// Gets or sets the sponsor identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type of sponsorship (1 Title, 2 Associate).
        /// </summary>
        public int SponsorshipType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the sponsor has a logo.
        /// </summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// The ticket picker of a public event: the header and the live tickets with their offers of today.
    /// </summary>
    public class PublicTicketPage
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the currency of the prices.
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether registration is open today.
        /// </summary>
        public bool RegistrationOpen { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation of the event can take online payments (its payment settings hold a key); a paid ticket can be checked out only then.
        /// </summary>
        public bool PaymentReady { get; set; }

        /// <summary>
        /// Gets or sets the tickets with their offers.
        /// </summary>
        public List<PublicTicketResult> Tickets { get; set; } = [];
    }

    /// <summary>
    /// A ticket of a public event: price, what is left, the order limits, the sales period and the offers of today.
    /// </summary>
    public class PublicTicketResult
    {
        /// <summary>
        /// Gets or sets the ticket identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name (the ticket type).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ticket is paid.
        /// </summary>
        public bool IsPaid { get; set; }

        /// <summary>
        /// Gets or sets the price (0 for a free ticket).
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the available quantity (0 = unlimited).
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Gets or sets the tickets left, or null when the quantity is unlimited.
        /// </summary>
        public int? Remaining { get; set; }

        /// <summary>
        /// Gets or sets the fewest tickets of an order.
        /// </summary>
        public int MinPerOrder { get; set; }

        /// <summary>
        /// Gets or sets the most tickets of an order.
        /// </summary>
        public int MaxPerOrder { get; set; }

        /// <summary>
        /// Gets or sets the first day of sales (the event's time zone).
        /// </summary>
        public string SalesStartDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first time of sales.
        /// </summary>
        public string SalesStartTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last day of sales.
        /// </summary>
        public string SalesEndDate { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last time of sales.
        /// </summary>
        public string SalesEndTime { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether now is within the sales period.
        /// </summary>
        public bool IsOnSale { get; set; }

        /// <summary>
        /// Gets or sets the offers (discounts) of the ticket valid today.
        /// </summary>
        public List<PublicOfferResult> Offers { get; set; } = [];
    }

    /// <summary>
    /// An offer (discount) of a ticket of a public event.
    /// </summary>
    public class PublicOfferResult
    {
        /// <summary>
        /// Gets or sets the ticket of the offer.
        /// </summary>
        public int TicketId { get; set; }

        /// <summary>
        /// Gets or sets the discount code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the offer type (1 Buy X Get Y Free, 2 Reduction, 3 Percentage).
        /// </summary>
        public int OfferType { get; set; }

        /// <summary>
        /// Gets or sets the tickets to buy of offer 1, or null.
        /// </summary>
        public int? BuyQuantity { get; set; }

        /// <summary>
        /// Gets or sets the free tickets of offer 1, or null.
        /// </summary>
        public int? GetQuantity { get; set; }

        /// <summary>
        /// Gets or sets the amount (offer 2) or the percentage (offer 3), or null.
        /// </summary>
        public decimal? Value { get; set; }

        /// <summary>
        /// Gets or sets who the offer applies to (1 all, 2 specific numbers, 3 a range), or null for offer 1.
        /// </summary>
        public int? AppliesTo { get; set; }

        /// <summary>
        /// Gets or sets the ticket numbers or the range, or null.
        /// </summary>
        public string? TicketNumbers { get; set; }

        /// <summary>
        /// Gets or sets the last day of the offer, or null.
        /// </summary>
        public DateTime? ValidTo { get; set; }
    }

    /// <summary>
    /// The registration form of a public event: the header and the questions in their order.
    /// </summary>
    public class PublicRegistrationFormResult
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the title of the form, or null.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Gets or sets the description of the form, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the questions.
        /// </summary>
        public List<RegistrationQuestionResult> Questions { get; set; } = [];
    }

    /// <summary>
    /// The file name of a public image (Event.usp_PublicEvent_Manage ActionId 6).
    /// </summary>
    public class PublicFileResult
    {
        /// <summary>
        /// Gets or sets the server-chosen file name.
        /// </summary>
        public string FileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// A person in charge of a public event (Event.usp_Contact_Manage ActionId 9): name, job title, company, phone and e-mail only; never the identifier, the notes or the category.
    /// </summary>
    public class PublicContactResult
    {
        /// <summary>
        /// Gets or sets the first name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name, or null.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the job title.
        /// </summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the company or individual name.
        /// </summary>
        public string Company { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number as typed.
        /// </summary>
        public string Phone { get; set; } = string.Empty;
    }

    /// <summary>
    /// The row that says an event is public (Event.usp_Contact_Manage ActionId 9, first result set); no row means the event is not public.
    /// </summary>
    public class PublicEventIdResult
    {
        /// <summary>
        /// Gets or sets the event identifier.
        /// </summary>
        public int EventId { get; set; }
    }
}
