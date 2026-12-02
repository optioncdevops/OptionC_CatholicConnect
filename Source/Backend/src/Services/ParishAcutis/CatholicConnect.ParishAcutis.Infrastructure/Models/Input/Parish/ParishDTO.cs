namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Parish
{
    /// <summary>
    /// The editable columns every parish save sends (add and update), as the multipart form fields of the parish form: the parish and its optional logo. The
    /// administrator account is only part of the add (ParishDTO): an update never reads or changes it. The diocese of an existing parish, the audit columns, the
    /// portal flags, the role and every user identifier are never part of the shared base.
    /// </summary>
    public class ParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the parish code (unique among the parishes and mission parishes of the diocese that are not deleted).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron saint.
        /// </summary>
        public string Patron { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the start date (sent as yyyy-MM-dd).
        /// </summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the establishment date (sent as yyyy-MM-dd), not before the start date.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id), saved on an add and on an update; required only when the country has states (the procedure refuses it otherwise),
        /// null for a country without states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip or postal code.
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
        /// Gets or sets the landline number, or null.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the parish office (required, unique among the parishes that are not deleted).
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the website address (http or https), or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the online member registration link is enabled (saved on an add and on an update).
        /// </summary>
        public bool IsMemberRegistrationEnabled { get; set; }

        /// <summary>
        /// Gets or sets the category of the parish (Customers Type).
        /// </summary>
        public CustomersType CustomersType { get; set; } = CustomersType.ActiveCustomers;

        /// <summary>
        /// Gets or sets the name of the parish priest, or null.
        /// </summary>
        public string? ParishPriest { get; set; }

        /// <summary>
        /// Gets or sets the logo (PNG or JPEG, at most 1 MB), or null for none.
        /// </summary>
        public IFormFile? Logo { get; set; }
    }

    /// <summary>
    /// Input DTO to add a parish with its administrator account: the base columns plus the diocese, and the parish priest, the pastors and the associate and
    /// assistant pastors (set only when the parish is created; later changes go through the Pastor Transfer of the Diocese portal). Bound from the multipart form of
    /// ParishController.SaveParish.
    /// </summary>
    public class ParishDTO: ParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the first name of the administrator account.
        /// </summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last name of the administrator account.
        /// </summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the gender of the administrator: 0 male, 1 female.
        /// </summary>
        public byte? AdminGender { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address of the administrator, which is also the user name of the parish portal sign-in.
        /// </summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the administrator account (required). Only its hash is stored and it
        /// is never returned.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password typed a second time.
        /// </summary>
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese the parish belongs to (dbo.Diocese.Id); it cannot be changed afterwards.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the parish priest (dbo.Parish.PastorId: an active pastor of the diocese who has no parish yet), or null. Labelled "Parish Priest" in the form.
        /// </summary>
        public int? PastorId { get; set; }

        /// <summary>
        /// Gets or sets the other pastors of the parish (dbo.ParishClergy RoleId 6, not the parish priest): active pastors of the diocese who have no parish yet, any
        /// number up to the clergy limit, none of them the parish priest or in another list (owner decision 2026-11-30, script 616).
        /// </summary>
        public List<int> PastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the associate pastors (role 11) of the diocese.
        /// </summary>
        public List<int> AssociatePastorIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the assistant pastors (role 12) of the diocese.
        /// </summary>
        public List<int> AssistantPastorIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to update a parish: the editable columns plus the identifier and the choice to remove the logo. The diocese, the pastor, the clergy and the
    /// administrator account (owner request 2026-11-26: asked for only when a parish is added) are not changed by an update. Bound from the multipart form of ParishController.UpdateParish.
    /// </summary>
    public class ParishUpdateDTO: ParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the parish to update.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the current logo is removed (ignored when a new logo is sent, which replaces it).
        /// </summary>
        public bool RemoveLogo { get; set; }
    }

    /// <summary>
    /// Query of the parish list: paging, search (prefix of the code or the name), sort (name, code, dioceseName, startedOn, establishedOn) and an optional
    /// diocese filter. Bound from the query string of ParishController.GetParishes.
    /// </summary>
    public class ParishQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the diocese the list is limited to, or null for the parishes of every diocese.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the Customers Type the list is limited to, or null for every category.
        /// </summary>
        public CustomersType? CustomersType { get; set; }
    }

    /// <summary>
    /// Query of the users of one parish: the parish plus paging, search (prefix of the last name, first name or e-mail) and sort (name, email, role, status).
    /// Bound from the query string of ParishController.GetParishUsers.
    /// </summary>
    public class ParishUserQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish whose users are listed.
        /// </summary>
        public int Id { get; set; }
    }
}
