namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Organization
{
    /// <summary>
    /// The columns every organisation output shows: the identifier, the name, the Donor and Event access and the Donor licence dates. One row of the Organization Access
    /// Rights list as it is (ParishAcutis.usp_Organization_Manage ActionId 6). Read from dbo.Organizations of optionccom_ed; never carries a logo file name.
    /// </summary>
    public class OrganizationAccessResult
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
        /// Gets or sets a value indicating whether the organisation has Donor access (dbo.Organizations.IsDMSAccess).
        /// </summary>
        public bool IsDmsAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has Event access (dbo.Organizations.IsEMSAccess).
        /// </summary>
        public bool IsEventAccess { get; set; }

        /// <summary>
        /// Gets or sets the first day of the Donor licence, or null.
        /// </summary>
        public DateTime? DmsStartDate { get; set; }

        /// <summary>
        /// Gets or sets the last day of the Donor licence, or null.
        /// </summary>
        public DateTime? DmsEndDate { get; set; }
    }

    /// <summary>
    /// The access columns plus the city and state, shown by the Organizations list and the organisation form.
    /// </summary>
    public class OrganizationBaseResult: OrganizationAccessResult
    {
        /// <summary>
        /// Gets or sets the city, or an empty text.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state abbreviation, or an empty text.
        /// </summary>
        public string State { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the Organizations list: the base columns plus the number of active donors (members with Donor access, role Admin or Donor, not deleted).
    /// Mapped by Dapper from result 1 of ParishAcutis.usp_Organization_Manage (ActionId 5).
    /// </summary>
    public class OrganizationListResult: OrganizationBaseResult
    {
        /// <summary>
        /// Gets or sets the number of active donors of the organisation.
        /// </summary>
        public int ActiveDonorCount { get; set; }
    }

    /// <summary>
    /// One organisation with every column of the form: the base columns plus the address, contact numbers and e-mail.
    /// Mapped by Dapper from ParishAcutis.usp_Organization_Manage (ActionId 4).
    /// </summary>
    public class OrganizationResult: OrganizationBaseResult
    {
        /// <summary>
        /// Gets or sets the street address, or an empty text.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ZIP code, or an empty text.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country, or an empty text.
        /// </summary>
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the phone number, or an empty text.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fax number, or an empty text.
        /// </summary>
        public string Fax { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation e-mail, or an empty text.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the organisation has a logo (dbo.Organizations.Logo is filled); set by the service from a second read
        /// (IOrganizationRepository.GetLogoFileNameAsync), not by the procedure.
        /// </summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// The outcome code every save of the organisation procedure answers (ActionId 1, 2 and 7).
    /// </summary>
    public class OrganizationOutcomeResult
    {
        /// <summary>
        /// Gets or sets the outcome code (OrganizationSaveOutcome; 1 saved).
        /// </summary>
        public int Outcome { get; set; }
    }

    /// <summary>
    /// The answer of an add or edit (ParishAcutis.usp_Organization_Manage ActionId 1 and 2): the outcome code and the organisation id (the new id after an add; 0 when
    /// the add was refused).
    /// </summary>
    public class OrganizationSaveResult: OrganizationOutcomeResult
    {
        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// The answer of an access-rights save (ParishAcutis.usp_Organization_Manage ActionId 7): the outcome (1) and the number of organisations changed (only those whose
    /// licence has not ended change).
    /// </summary>
    public class OrganizationAccessSaveResult: OrganizationOutcomeResult
    {
        /// <summary>
        /// Gets or sets the number of organisations changed.
        /// </summary>
        public int RowsAffected { get; set; }
    }

    /// <summary>
    /// The answer of a logo save or removal (QueryText.OrganizationLogoSet and OrganizationLogoClear): the outcome (1 done, 2 unknown organisation or no logo) and the
    /// file name that was replaced or removed, which the service deletes from the file folder. Never sent to the client.
    /// </summary>
    public class OrganizationLogoSaveResult: OrganizationOutcomeResult
    {
        /// <summary>
        /// Gets or sets the replaced or removed file name, or null.
        /// </summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// One option of the State or Country select of the organisation form: the id, the name and the code (the state abbreviation; the country code).
    /// </summary>
    public class OrganizationLookupResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name shown in the select.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code (the state abbreviation the form saves; the country code).
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// The lists of the organisation form (ParishAcutis.usp_Organization_Manage ActionId 8): the states, then the enabled countries with the United States first.
    /// The form saves the state abbreviation and the country name, as Donor does.
    /// </summary>
    public class OrganizationOptionsResult
    {
        /// <summary>
        /// Gets or sets the states.
        /// </summary>
        public List<OrganizationLookupResult> States { get; set; } = [];

        /// <summary>
        /// Gets or sets the countries.
        /// </summary>
        public List<OrganizationLookupResult> Countries { get; set; } = [];
    }
}
