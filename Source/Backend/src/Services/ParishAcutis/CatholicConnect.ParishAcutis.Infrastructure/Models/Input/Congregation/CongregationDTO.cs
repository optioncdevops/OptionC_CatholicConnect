namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Congregation
{
    /// <summary>
    /// The editable columns every congregation save sends (add and update), as the JSON body of the congregation form. The audit columns and the logo are never
    /// part of it (the logo has its own upload). A pontifical congregation's home diocese and a women's congregation's IsClerical are not stored.
    /// </summary>
    public class CongregationBaseDTO
    {
        /// <summary>
        /// Gets or sets the kind: 1 Men, 2 Women (the CongregationType enum).
        /// </summary>
        public byte CongregationType { get; set; }

        /// <summary>
        /// Gets or sets the name (unique per type among the live congregations).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the abbreviation (postnominal letters such as SJ), or null.
        /// </summary>
        public string? Abbreviation { get; set; }

        /// <summary>
        /// Gets or sets the canonical right: 1 Pontifical, 2 Diocesan.
        /// </summary>
        public byte CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets the form: 1 Religious Institute, 2 Society Of Apostolic Life.
        /// </summary>
        public byte InstituteForm { get; set; }

        /// <summary>
        /// Gets or sets whether a men's congregation is clerical (true) or lay (false); null for a women's congregation.
        /// </summary>
        public bool? IsClerical { get; set; }

        /// <summary>
        /// Gets or sets the home diocese (dbo.Diocese.Id), required for a congregation of diocesan right.
        /// </summary>
        public int? HomeDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the founder, or null.
        /// </summary>
        public string? Founder { get; set; }

        /// <summary>
        /// Gets or sets the place of foundation, or null.
        /// </summary>
        public string? FoundedPlace { get; set; }

        /// <summary>
        /// Gets or sets the founding year (1000 to the current year), or null.
        /// </summary>
        public short? FoundedYear { get; set; }

        /// <summary>
        /// Gets or sets the charism (plain text), or null.
        /// </summary>
        public string? Charism { get; set; }

        /// <summary>
        /// Gets or sets the feast day, or null.
        /// </summary>
        public string? FeastDay { get; set; }

        /// <summary>
        /// Gets or sets the address of the generalate, or null.
        /// </summary>
        public string? GeneralateAddress { get; set; }

        /// <summary>
        /// Gets or sets the city of the generalate, or null.
        /// </summary>
        public string? GeneralateCity { get; set; }

        /// <summary>
        /// Gets or sets the country of the generalate (dbo.Country.Id), or null.
        /// </summary>
        public int? GeneralateCountryId { get; set; }

        /// <summary>
        /// Gets or sets the website address (http or https), or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the congregation is active (offered to the dioceses).
        /// </summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add a congregation to the master. Bound from the JSON body of CongregationController.SaveCongregation.
    /// </summary>
    public class CongregationDTO: CongregationBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a congregation of the master: the editable columns plus the identifier. Bound from the JSON body of CongregationController.UpdateCongregation.
    /// </summary>
    public class CongregationUpdateDTO: CongregationBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the congregation to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the congregation master list: paging, search (prefix of the name or the abbreviation), sort (name, abbreviation, type, right, dioceses) and the
    /// optional type, right and active filters. Bound from the query string of CongregationController.GetCongregations.
    /// </summary>
    public class CongregationQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the type filter (1 Men, 2 Women), or null for both.
        /// </summary>
        public byte? CongregationType { get; set; }

        /// <summary>
        /// Gets or sets the canonical right filter (1 Pontifical, 2 Diocesan), or null for both.
        /// </summary>
        public byte? CanonicalRight { get; set; }

        /// <summary>
        /// Gets or sets the active filter, or null for all.
        /// </summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// Query of the congregation options: the active congregations of an optional type whose name or abbreviation starts with the search text, at most PageSize
    /// rows (the Link To Existing picker), plus the live dioceses (the home diocese select). Bound from the query string of CongregationController.GetCongregationOptions.
    /// </summary>
    public class CongregationOptionQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the type (1 Men, 2 Women), or null for both.
        /// </summary>
        public byte? CongregationType { get; set; }
    }

    /// <summary>
    /// Input DTO of the logo upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of CongregationController.SaveCongregationLogo.
    /// </summary>
    public class CongregationLogoDTO
    {
        /// <summary>
        /// Gets or sets the congregation identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the uploaded image.
        /// </summary>
        public IFormFile? Image { get; set; }
    }
}
