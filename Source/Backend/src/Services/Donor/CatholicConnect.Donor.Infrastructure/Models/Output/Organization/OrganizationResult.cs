namespace CatholicConnect.Donor.Infrastructure.Models.Output.Organization
{
    /// <summary>
    /// One row of the organisation access rights (Donor.usp_Organization_Manage ActionId 6) and the base of the other organisation outputs:
    /// the organisation, its Donor (DMS) licence and its Event (EMS) access. (The id and name pair of AccountBaseResult's base is not reused, so the organisation
    /// outputs stay within three levels.)
    /// </summary>
    public class OrganizationBaseResult
    {
        /// <summary>
        /// Gets or sets the organisation identifier (dbo.Organizations.OrganizationId).
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the Donor (DMS) licence is switched on.
        /// </summary>
        public bool IsDmsAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Event (EMS) access is switched on (dbo.Organizations.IsEMSAccess).
        /// </summary>
        public bool IsEventAccess { get; set; }

        /// <summary>
        /// Gets or sets the first day of the licence, or null when none is stored.
        /// </summary>
        public DateTime? DmsStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the licence, or null when none is stored.
        /// </summary>
        public DateTime? DmsEndDate { get; set; }
    }

    /// <summary>
    /// The columns the organisation list and the organisation form both show: the place and whether a logo is stored.
    /// </summary>
    public class OrganizationSummaryResult: OrganizationBaseResult
    {
        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state abbreviation (dbo.Organizations.OrgState).
        /// </summary>
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether a logo is stored (GetLogo answers it).
        /// </summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// One row of the organisation list of the SuperAdmin (Donor.usp_Organization_Manage ActionId 5).
    /// </summary>
    public class OrganizationListResult: OrganizationSummaryResult
    {
        /// <summary>
        /// Gets or sets the number of members with access, not deleted, with role Admin or Donor.
        /// </summary>
        public int ActiveDonorCount { get; set; }
    }

    /// <summary>
    /// Every field of the organisation form (Donor.usp_Organization_Manage ActionId 4). The stored logo name is not part of it.
    /// </summary>
    public class OrganizationDetailResult: OrganizationSummaryResult
    {
        /// <summary>
        /// Gets or sets the address.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country name (dbo.Organizations.OrgCountry).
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
        /// Gets or sets the organisation e-mail (also the first Admin's sign-in; not editable).
        /// </summary>
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome of an organisation create or update (Donor.usp_Organization_Manage ActionId 1 and 2).
    /// </summary>
    public class OrganizationSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the organisation identifier (the new one after a create; 0 when nothing was created).
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The outcome of a logo change (Donor.usp_Organization_Manage ActionId 8): the file name it replaced, which the service deletes.
    /// </summary>
    public class OrganizationLogoResult: OrganizationSaveResult
    {
        /// <summary>
        /// Gets or sets the file name of the logo that was replaced, or null.
        /// </summary>
        public string? PreviousFileName { get; set; }
    }
}
