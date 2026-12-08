namespace CatholicConnect.Institution.Infrastructure.Models.Input.StaffRecognition
{
    /// <summary>
    /// The fields of a recognition (Institution.StaffRecognition, script 839): title, who gave it, the date, the milestone it confirms and a note. Shared by the add and the update.
    /// </summary>
    public class StaffRecognitionFieldsDTO
    {
        /// <summary>Gets or sets the title (for example "25 Years Of Service").</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets who gave the award, or null.</summary>
        public string? AwardedBy { get; set; }

        /// <summary>Gets or sets the date of the award; not in the future.</summary>
        public DateTime? AwardedOn { get; set; }

        /// <summary>Gets or sets the milestone the award confirms (5, 10 or 25 years), or null.</summary>
        public byte? MilestoneYears { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The body of StaffRecognitionController.SaveStaffRecognition: the staff row of the person and the fields. Checked by StaffRecognitionDTOValidator.
    /// </summary>
    public class StaffRecognitionDTO: StaffRecognitionFieldsDTO
    {
        /// <summary>Gets or sets any live staff row (dbo.InstitutionStaff.Id) of the person in the token's institution.</summary>
        public int StaffId { get; set; }
    }

    /// <summary>
    /// The body of StaffRecognitionController.UpdateStaffRecognition: the award and the fields. Checked by StaffRecognitionUpdateDTOValidator.
    /// </summary>
    public class StaffRecognitionUpdateDTO: StaffRecognitionFieldsDTO
    {
        /// <summary>Gets or sets the award (Institution.StaffRecognition.Id) of the token's institution.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The query of a person's recognitions: the shared paging, search (prefix of the title) and sort (title, awardedOn), and the person's staff row. Bound from the query
    /// string of StaffRecognitionController.GetStaffRecognitions.
    /// </summary>
    public class StaffRecognitionQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets any live staff row of the person.</summary>
        public int StaffId { get; set; }
    }
}
