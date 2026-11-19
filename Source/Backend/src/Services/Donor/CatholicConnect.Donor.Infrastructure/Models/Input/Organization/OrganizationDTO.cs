namespace CatholicConnect.Donor.Infrastructure.Models.Input.Organization
{
    /// <summary>
    /// Input DTO of the organisation form fields that a create and an update share (SuperAdmin). The state is the abbreviation and the
    /// country the name (the legacy columns store them so); phone and fax are 10 digits.
    /// </summary>
    public class OrganizationBaseDTO
    {
        /// <summary>
        /// Gets or sets the organisation name (required, at most 250 characters).
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the address (required, at most 300 characters).
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city (required, at most 100 characters).
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state abbreviation (required, the code of GetStates).
        /// </summary>
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the zip code (required, 5 digits or zip+4).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country name (required, the name of GetCountries).
        /// </summary>
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (required, 10 digits).
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fax number (required, 10 digits; legacy).
        /// </summary>
        public string Fax { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the Donor (DMS) licence is switched on.
        /// </summary>
        public bool IsDmsAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Event (EMS) licence is switched on (Event Access; default false). On a create the first Admin
        /// becomes an Event Manager; the licence dates are the same as the Donor ones.
        /// </summary>
        public bool IsEventAccess { get; set; }

        /// <summary>
        /// Gets or sets the first day of the licence (required).
        /// </summary>
        public DateTime? DmsStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the licence (required, not before the start date).
        /// </summary>
        public DateTime? DmsEndDate { get; set; }
    }

    /// <summary>
    /// Input DTO of an organisation create: the shared fields, the organisation e-mail (the first Admin's sign-in) and the first Admin's password.
    /// </summary>
    public class OrganizationCreateDTO: OrganizationBaseDTO
    {
        /// <summary>
        /// Gets or sets the organisation e-mail (required, at most 50 characters, not used by another organisation).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first Admin's password (the strength rule); ignored when the e-mail already has an account, which keeps its own.
        /// </summary>
        public string AdminPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of an organisation update: the shared fields of the organisation to change. The e-mail is not editable.
    /// </summary>
    public class OrganizationUpdateDTO: OrganizationBaseDTO
    {
        /// <summary>
        /// Gets or sets the organisation to change.
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// Query DTO of the organisation lists (the organisation list and the access rights): paging, search on the name prefix or the exact id,
    /// and sortBy name (default), id or endDate.
    /// </summary>
    public class OrganizationQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// One row of an organisation access-rights save.
    /// </summary>
    public class OrganizationAccessItemDTO
    {
        /// <summary>
        /// Gets or sets the organisation.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Donor (DMS) licence is switched on.
        /// </summary>
        public bool IsDmsAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Event (EMS) licence is switched on.
        /// </summary>
        public bool IsEventAccess { get; set; }
    }

    /// <summary>
    /// Input DTO of an organisation access-rights save: the rows of one page (1 to 100).
    /// </summary>
    public class OrganizationAccessDTO
    {
        /// <summary>
        /// Gets or sets the rows to save.
        /// </summary>
        public List<OrganizationAccessItemDTO> Items { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of an organisation logo upload (multipart form fields "organizationId" and "file").
    /// </summary>
    public class OrganizationLogoDTO: ImageUploadDTO
    {
        /// <summary>
        /// Gets or sets the organisation whose logo is replaced.
        /// </summary>
        public int OrganizationId { get; set; }
    }
}
