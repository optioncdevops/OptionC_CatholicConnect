namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Organization
{
    /// <summary>
    /// The Donor and Event access of an organisation, the two switches every save of the organisation screens carries (the form and an access-rights row).
    /// </summary>
    public class OrganizationAccessFlagsDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether the organisation has Donor access.
        /// </summary>
        public bool IsDmsAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has Event access.
        /// </summary>
        public bool IsEventAccess { get; set; }
    }

    /// <summary>
    /// The editable columns every organisation save has (add and edit): name, address, contacts, the access switches and the Donor licence dates.
    /// The creator is the signed-in user (UserContextData), never a value of the request.
    /// </summary>
    public class OrganizationBaseDTO: OrganizationAccessFlagsDTO
    {
        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the street address.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state abbreviation (two letters, dbo.States_Full.StateAbbr of optionccom_ed).
        /// </summary>
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the zip code (5 digits or ZIP+4).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country name (dbo.Countries.Country of optionccom_ed).
        /// </summary>
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number (10 digits).
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fax number (10 digits).
        /// </summary>
        public string Fax { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first day of the Donor licence.
        /// </summary>
        public DateTime? DmsStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the Donor licence.
        /// </summary>
        public DateTime? DmsEndDate { get; set; }
    }

    /// <summary>
    /// Input of the add: the base columns plus the organisation e-mail, which is also the sign-in of its first Admin account, and that account's password.
    /// </summary>
    public class OrganizationCreateDTO: OrganizationBaseDTO
    {
        /// <summary>
        /// Gets or sets the organisation e-mail (the first Admin account's sign-in).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the first Admin account; the procedure encrypts it in SQL Server and it is never returned.
        /// </summary>
        public string AdminPassword { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input of the edit: the base columns plus the organisation identifier. The e-mail and the Admin password are not changed here.
    /// </summary>
    public class OrganizationUpdateDTO: OrganizationBaseDTO
    {
        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// Query of the Organizations list and of the Organization Access Rights list: paging, search (every column the grid shows, anywhere in the text) and sort ("id",
    /// "endDate", anything else the name; the procedure's CASE list is the whitelist). Bound from the query string; no filter of its own.
    /// </summary>
    public class OrganizationQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The Donor and Event access of one organisation, as the access-rights screen sends it.
    /// </summary>
    public class OrganizationAccessItemDTO: OrganizationAccessFlagsDTO
    {
        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// Input DTO of the organisation logo upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of OrganizationController.SaveOrganizationLogo.
    /// </summary>
    public class OrganizationLogoDTO
    {
        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the uploaded image.
        /// </summary>
        public IFormFile? Image { get; set; }
    }

    /// <summary>
    /// Input of the access-rights save: the rows of the page (1 to 100, each organisation once).
    /// </summary>
    public class OrganizationAccessDTO
    {
        /// <summary>
        /// Gets or sets the rows to save.
        /// </summary>
        public List<OrganizationAccessItemDTO> Items { get; set; } = [];
    }
}
