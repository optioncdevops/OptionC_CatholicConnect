namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Settings
{
    /// <summary>
    /// A row of a Settings list to act on (delete).
    /// </summary>
    public class SettingsIdDTO
    {
        /// <summary>Gets or sets the row identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A year level to add (Id 0) or change (URD 5.4).
    /// </summary>
    public class YearLevelDTO: SettingsIdDTO
    {
        /// <summary>Gets or sets the name ("Theology I").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the stage: 1 to 4, or 5 Minor Seminary pathway.</summary>
        public int StageId { get; set; }

        /// <summary>Gets or sets a value indicating whether the year level is active.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Moves a year level one place up (-1) or down (1).
    /// </summary>
    public class YearLevelMoveDTO: SettingsIdDTO
    {
        /// <summary>Gets or sets the step: -1 up, 1 down.</summary>
        public int Step { get; set; }
    }

    /// <summary>
    /// A grade of the seminary's scale to add (Id 0) or change (no GPA: grade, description and passing only).
    /// </summary>
    public class GradeScaleDTO: SettingsIdDTO
    {
        /// <summary>Gets or sets the grade ("A-").</summary>
        public string Grade { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the grade passes.</summary>
        public bool IsPassing { get; set; }

        /// <summary>Gets or sets a value indicating whether the grade is active.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// A value of a master list to add (Id 0) or change: course areas, placement types, status change reasons, admissions checklist items, rating scale, document types.
    /// </summary>
    public class MasterValueDTO: SettingsIdDTO
    {
        /// <summary>Gets or sets the list: 1 Course Area, 2 Placement Type, 3 Status Change Reason, 4 Admissions Checklist Item, 5 Rating Scale, 6 Document Type.</summary>
        public int MasterType { get; set; }

        /// <summary>Gets or sets the value.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets the credit category of a course area (1 Philosophy, 2 Undergraduate Theology), or null.</summary>
        public int? CreditCategory { get; set; }

        /// <summary>Gets or sets a value indicating whether a checklist item is required.</summary>
        public bool IsRequired { get; set; }

        /// <summary>Gets or sets a value indicating whether a checklist item or document type needs the Confidential Documents right.</summary>
        public bool IsConfidential { get; set; }

        /// <summary>Gets or sets a value indicating whether a checklist item has an expiry date.</summary>
        public bool HasExpiry { get; set; }

        /// <summary>Gets or sets the status change types a reason is offered for (1 Leave Of Absence to 5 Readmission); empty for every type.</summary>
        public List<int> AppliesTo { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the value is active.</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// The theology prerequisite minimums (URD 5.5; PPF 30 and 12) and the retention of closed records (URD 9.1; default 2 years).
    /// </summary>
    public class SettingValuesDTO
    {
        /// <summary>Gets or sets the philosophy credit hours needed before Theology I.</summary>
        public decimal PhilosophyCreditMinimum { get; set; }

        /// <summary>Gets or sets the undergraduate theology credit hours needed before Theology I.</summary>
        public decimal TheologyCreditMinimum { get; set; }

        /// <summary>Gets or sets the years closed records are kept.</summary>
        public int RetentionYears { get; set; }
    }
}
