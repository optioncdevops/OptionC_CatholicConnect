namespace CatholicConnect.Parish.Infrastructure.Models.Input.MassSchedule
{
    /// <summary>
    /// One time of a mass schedule: the start, the place (of the parish), the language and a note.
    /// </summary>
    public class MassScheduleTimeDTO
    {
        /// <summary>Gets or sets the start time (required).</summary>
        public TimeSpan? StartsAt { get; set; }

        /// <summary>Gets or sets the place (Parish.MassPlace of the parish, required).</summary>
        public int PlaceId { get; set; }

        /// <summary>Gets or sets the language (dbo.Language, required).</summary>
        public int LanguageId { get; set; }

        /// <summary>Gets or sets the note, or null (at most 150 characters).</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The columns every mass schedule save sends (add and update): the date and the description of a feast or special service, the days of a weekly or
    /// monthly schedule and the times.
    /// </summary>
    public class MassScheduleBaseDTO
    {
        /// <summary>Gets or sets the date (required for a feast celebration or a special service, ignored otherwise).</summary>
        public DateTime? ScheduleDate { get; set; }

        /// <summary>Gets or sets the description, or null (at most 150 characters; required for a feast celebration or a special service).</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the days (Parish.MassDay: weekly days for a weekly schedule, monthly days for a monthly one, none otherwise).</summary>
        public List<byte> DayIds { get; set; } = [];

        /// <summary>Gets or sets the times (at least one; replaced as a set on every save).</summary>
        public List<MassScheduleTimeDTO> Times { get; set; } = [];
    }

    /// <summary>
    /// Input DTO to add a mass schedule: the shared columns, the church (the parish or one of its mission parishes) and the type. The parish is the token's.
    /// Bound from the JSON body of MassScheduleController.SaveMassSchedule.
    /// </summary>
    public class MassScheduleDTO: MassScheduleBaseDTO
    {
        /// <summary>Gets or sets the church: the signed-in parish or one of its mission parishes.</summary>
        public int ChurchId { get; set; }

        /// <summary>Gets or sets the type (Parish.MassType 1 to 5).</summary>
        public byte TypeId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a mass schedule: the shared columns and the identifier (the church and the type are the row's). Bound from the JSON body of
    /// MassScheduleController.UpdateMassSchedule.
    /// </summary>
    public class MassScheduleUpdateDTO: MassScheduleBaseDTO
    {
        /// <summary>Gets or sets the identifier of the schedule to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add or rename a place of the mass schedule. Bound from the JSON body of MassPlaceController.SaveMassPlace (Id 0) and UpdateMassPlace.
    /// </summary>
    public class MassPlaceDTO
    {
        /// <summary>Gets or sets the identifier (ignored by the add).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the place name (required, at most 50 characters, unique in the parish).</summary>
        public string Name { get; set; } = string.Empty;
    }
}
