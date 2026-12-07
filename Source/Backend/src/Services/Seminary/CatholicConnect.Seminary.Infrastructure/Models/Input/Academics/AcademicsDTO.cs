namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Academics
{
    /// <summary>
    /// The courses of a semester: paging, search, sort (Code, Title, Faculty) and the semester.
    /// </summary>
    public class CourseQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the semester.</summary>
        public int SemesterId { get; set; }
    }

    /// <summary>
    /// The transcripts list: paging, search and sort (Name, Credits, LastRelease).
    /// </summary>
    public class TranscriptQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Set Up Semester (Administration group): the academic year, the term and the dates.
    /// </summary>
    public class SemesterDTO
    {
        /// <summary>Gets or sets the academic year.</summary>
        public int AcademicYearId { get; set; }

        /// <summary>Gets or sets the term: 1 Fall, 2 January Term, 3 Spring, 4 Summer.</summary>
        public byte Term { get; set; }

        /// <summary>Gets or sets the first day, or null.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day, or null.</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// Add Course (Administration group); the base of Edit Course.
    /// </summary>
    public class CourseDTO
    {
        /// <summary>Gets or sets the semester.</summary>
        public int SemesterId { get; set; }

        /// <summary>Gets or sets the course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the course area (list 1).</summary>
        public int AreaId { get; set; }

        /// <summary>Gets or sets the credit hours.</summary>
        public decimal CreditHours { get; set; }

        /// <summary>Gets or sets the grading mode: 1 Grade Scale, 2 Pass/Fail (kept once a grade is entered).</summary>
        public byte GradingMode { get; set; } = 1;

        /// <summary>Gets or sets the Faculty member who teaches it, or null.</summary>
        public int? FacultyStaffId { get; set; }
    }

    /// <summary>
    /// Edit Course (Administration group): the course and its new details.
    /// </summary>
    public class UpdateCourseDTO: CourseDTO
    {
        /// <summary>Gets or sets the course.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A course: the identifier the enrollment and the grades carry.
    /// </summary>
    public class CourseRefDTO
    {
        /// <summary>Gets or sets the course.</summary>
        public int CourseId { get; set; }
    }

    /// <summary>
    /// Enroll Seminarians (Administration group): everyone in formation of a year level, or the picked seminarians.
    /// </summary>
    public class EnrollDTO: CourseRefDTO
    {
        /// <summary>Gets or sets the year level, or null to enroll the picked seminarians.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets the picked seminarians (when no year level is given).</summary>
        public List<int> SeminarianIds { get; set; } = [];
    }

    /// <summary>
    /// The grade of one enrolled seminarian: at most one of a scale grade, Pass/Fail or a special grade (all null clears it).
    /// </summary>
    public class GradeEntryDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the grade of the seminary's scale (Grade Scale courses), or null.</summary>
        public int? GradeScaleId { get; set; }

        /// <summary>Gets or sets Pass (1) or Fail (2) (Pass/Fail courses), or null.</summary>
        public byte? PassFail { get; set; }

        /// <summary>Gets or sets Incomplete (1) or Withdrawn (2), or null.</summary>
        public byte? SpecialGrade { get; set; }

        /// <summary>Gets or sets the teacher's comment, or null.</summary>
        public string? Comment { get; set; }
    }

    /// <summary>
    /// Save Grades and Submit Grades (the course's Faculty member or an Admin).
    /// </summary>
    public class GradesDTO: CourseRefDTO
    {
        /// <summary>Gets or sets the grades.</summary>
        public List<GradeEntryDTO> Grades { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether the grades are handed in (every enrolled seminarian needs one).</summary>
        public bool Submit { get; set; }
    }

    /// <summary>
    /// Lock Semester (Administration group).
    /// </summary>
    public class LockSemesterDTO
    {
        /// <summary>Gets or sets the semester.</summary>
        public int SemesterId { get; set; }

        /// <summary>Gets or sets a value indicating whether missing grades are marked Incomplete.</summary>
        public bool MarkIncomplete { get; set; }
    }

    /// <summary>
    /// Release Transcript (Admin): the seminarian, the academic year it covers and a note.
    /// </summary>
    public class TranscriptReleaseDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the academic year the release covers, or null for the whole transcript.</summary>
        public int? AcademicYearId { get; set; }

        /// <summary>Gets or sets a note, or null.</summary>
        public string? Note { get; set; }
    }
}
