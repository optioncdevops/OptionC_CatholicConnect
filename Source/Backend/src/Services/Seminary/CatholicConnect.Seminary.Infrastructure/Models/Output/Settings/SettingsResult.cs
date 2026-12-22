namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Settings
{
    /// <summary>
    /// One year level of the seminary.
    /// </summary>
    public class YearLevelResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the stage.</summary>
        public byte StageId { get; set; }

        /// <summary>Gets or sets the position in the order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets a value indicating whether the year level is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether a seminarian or a stage record refers to the year level (it cannot be deleted then).</summary>
        public bool IsInUse { get; set; }
    }

    /// <summary>
    /// One grade of the seminary's scale.
    /// </summary>
    public class GradeScaleResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the position in the order.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets the grade.</summary>
        public string Grade { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the grade passes.</summary>
        public bool IsPassing { get; set; }

        /// <summary>Gets or sets a value indicating whether the grade is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One value of a master list.
    /// </summary>
    public class MasterValueResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the list: 1 Course Area to 6 Document Type.</summary>
        public byte MasterType { get; set; }

        /// <summary>Gets or sets the value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets the code of a value the system recognises (CONSENT, PSYCHOLOGICAL ...), or null; such a value cannot be deleted.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the position in the list.</summary>
        public int SortOrder { get; set; }

        /// <summary>Gets or sets the credit category of a course area, or null.</summary>
        public byte? CreditCategory { get; set; }

        /// <summary>Gets or sets a value indicating whether a checklist item is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets a value indicating whether the value needs the Confidential Documents right.</summary>
        public bool IsConfidential { get; set; }

        /// <summary>Gets or sets a value indicating whether a checklist item has an expiry date.</summary>
        public bool HasExpiry { get; set; }

        /// <summary>Gets or sets the change types a reason is offered for, comma separated, or null for every type.</summary>
        public string? AppliesTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the value is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The prerequisite minimums and the retention of the seminary.
    /// </summary>
    public class SettingValuesResult
    {
        /// <summary>Gets or sets the philosophy credit hours needed before Theology I.</summary>
        public decimal PhilosophyCreditMinimum { get; set; }

        /// <summary>Gets or sets the undergraduate theology credit hours needed before Theology I.</summary>
        public decimal TheologyCreditMinimum { get; set; }

        /// <summary>Gets or sets the years closed records are kept.</summary>
        public byte RetentionYears { get; set; }
    }

    /// <summary>
    /// Every list of Administration > Settings.
    /// </summary>
    public class SettingsResult
    {
        /// <summary>Gets or sets the year levels in order.</summary>
        public List<YearLevelResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the grade scale in order.</summary>
        public List<GradeScaleResult> GradeScale { get; set; } = [];

        /// <summary>Gets or sets the values of every master list.</summary>
        public List<MasterValueResult> MasterValues { get; set; } = [];

        /// <summary>Gets or sets the prerequisite minimums and the retention.</summary>
        public SettingValuesResult Values { get; set; } = new();
    }
}
