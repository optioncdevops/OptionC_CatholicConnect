namespace CatholicConnect.Diocese.Infrastructure.Models.Input.Parish
{
    /// <summary>
    /// The columns a parish and a mission parish share (dbo.Parish): name, patron, dates, address and contacts. The diocese and the audit
    /// columns are never part of a body.
    /// </summary>
    public class ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets address line 1.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets address line 2.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id).
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id).
        /// </summary>
        public int CountryId { get; set; }

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the landline number.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the parish office.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the website address.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the history text.
        /// </summary>
        public string? History { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The columns every parish save sends (add and update): the shared place columns, the vicariate and the landmark. The parish administrator
    /// account (the login of the parish portal) is only part of the add (ParishDTO).
    /// </summary>
    public class ParishBaseDTO: ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the vicariate of the parish, or null.
        /// </summary>
        public int? VicariateId { get; set; }

        /// <summary>
        /// Gets or sets the landmark.
        /// </summary>
        public string? Landmark { get; set; }
    }

    /// <summary>
    /// Input DTO to add a parish: the base columns plus the code (required only when the diocese does not generate codes), the parish priest, the pastors and the
    /// associate and assistant pastors (set only when the parish is created; later changes go through Pastor Transfer), and the parish administrator account.
    /// A person is in one list only (script 614: any number of pastors, one parish priest).
    /// </summary>
    public class ParishDTO: ParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the parish code (Id on the form); ignored when the diocese generates codes.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the parish priest (dbo.Parish.PastorId: an active pastor of the diocese who has no parish yet), or null.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the pastors who are not the parish priest (dbo.ParishClergy role 6): active pastors of the diocese who have no parish yet.
        /// </summary>
        public List<int> PastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the associate pastors (role 11).
        /// </summary>
        public List<int> AssociatePastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the assistant pastors (role 12).
        /// </summary>
        public List<int> AssistantPastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the first name of the parish administrator.
        /// </summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the parish administrator.
        /// </summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender of the parish administrator.
        /// </summary>
        public Gender? AdminGender { get; set; }

        /// <summary>
        /// Gets or sets the login e-mail of the parish administrator.
        /// </summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the parish administrator: required.
        /// Only its hash is stored; it is never returned.
        /// </summary>
        public string? AdminPassword { get; set; }

        /// <summary>
        /// Gets or sets the password typed a second time; it must equal AdminPassword.
        /// </summary>
        public string? AdminConfirmPassword { get; set; }
    }

    /// <summary>
    /// Input DTO to update a parish: the base columns plus the identifier. The code, the pastor, the clergy and the administrator account (owner request
    /// 2026-11-26: asked for only when a parish is added) are not changed by an update.
    /// </summary>
    public class ParishUpdateDTO: ParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the parish to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the parish list: paging, search (prefix of the name or the code), sort (code, name, patron, vicariateName, establishedOn,
    /// pastorName, city) and an optional vicariate filter (the parish grid of the vicariate edit page).
    /// </summary>
    public class ParishQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the vicariate the list is limited to, or null for every parish of the diocese.
        /// </summary>
        public int? VicariateId { get; set; }
    }

    /// <summary>
    /// Input DTO of the logo upload of a parish of the diocese (PNG or JPEG, at most 1 MB). Bound from the multipart form of ParishController.SaveParishLogo, sent by
    /// the Add/Edit Parish form after the parish is saved.
    /// </summary>
    public class ParishLogoDTO: DioceseImageDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the parish the logo belongs to.
        /// </summary>
        public int Id { get; set; }
    }
}
