namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Academics
{
    /// <summary>
    /// What the caller may do on the Academics pages.
    /// </summary>
    public class AcademicsCallerResult
    {
        /// <summary>Gets or sets a value indicating whether the caller is an Admin (transcripts).</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is an Admin with the Administration group (semesters, courses, enrollment, lock).</summary>
        public bool CanAdminister { get; set; }
    }

    /// <summary>
    /// A semester.
    /// </summary>
    public class SemesterResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the academic year.</summary>
        public int AcademicYearId { get; set; }

        /// <summary>Gets or sets the name of the academic year.</summary>
        public string AcademicYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the term: 1 Fall, 2 January Term, 3 Spring, 4 Summer.</summary>
        public byte Term { get; set; }

        /// <summary>Gets or sets the first day, or null.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day, or null.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the status: 1 Open, 2 Grading, 3 Locked.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets when it was locked, or null.</summary>
        public DateTime? LockedAt { get; set; }
    }

    /// <summary>
    /// A course area in the lists.
    /// </summary>
    public class AreaOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the credit category: 1 Philosophy, 2 Undergraduate Theology, or null.</summary>
        public byte? CreditCategory { get; set; }
    }

    /// <summary>
    /// A grade of the seminary's scale in the lists.
    /// </summary>
    public class GradeOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets a value indicating whether the grade earns the credits.</summary>
        public bool IsPassing { get; set; }
    }

    /// <summary>
    /// The lists of the Academics pages and what the caller may do.
    /// </summary>
    public class AcademicsLookupsResult
    {
        /// <summary>Gets or sets what the caller may do.</summary>
        public AcademicsCallerResult Caller { get; set; } = new();

        /// <summary>Gets or sets the semesters, newest first.</summary>
        public List<SemesterResult> Semesters { get; set; } = [];

        /// <summary>Gets or sets the academic years.</summary>
        public List<AcademicYearOptionResult> AcademicYears { get; set; } = [];

        /// <summary>Gets or sets the active course areas.</summary>
        public List<AreaOptionResult> Areas { get; set; } = [];

        /// <summary>Gets or sets the active Faculty.</summary>
        public List<AdmissionOptionResult> Faculty { get; set; } = [];

        /// <summary>Gets or sets the active year levels.</summary>
        public List<YearLevelOptionResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the active grade scale.</summary>
        public List<GradeOptionResult> Grades { get; set; } = [];

        /// <summary>Gets or sets the seminarians in formation (Administration group only).</summary>
        public List<SeminarianOptionResult> Seminarians { get; set; } = [];
    }

    /// <summary>
    /// The columns a course shows in the list and on its page.
    /// </summary>
    public class CourseBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the semester.</summary>
        public int SemesterId { get; set; }

        /// <summary>Gets or sets the course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the course area.</summary>
        public int AreaId { get; set; }

        /// <summary>Gets or sets the name of the course area.</summary>
        public string AreaName { get; set; } = string.Empty;

        /// <summary>Gets or sets the credit hours.</summary>
        public decimal CreditHours { get; set; }

        /// <summary>Gets or sets the grading mode: 1 Grade Scale, 2 Pass/Fail.</summary>
        public byte GradingMode { get; set; }

        /// <summary>Gets or sets the Faculty member, or null.</summary>
        public int? FacultyStaffId { get; set; }

        /// <summary>Gets or sets the Faculty member's name, or null.</summary>
        public string? FacultyName { get; set; }

        /// <summary>Gets or sets the semester status: 1 Open, 2 Grading, 3 Locked.</summary>
        public byte SemesterStatus { get; set; }
    }

    /// <summary>
    /// One row of the courses list.
    /// </summary>
    public class CourseListResult: CourseBaseResult
    {
        /// <summary>Gets or sets the number of seminarians enrolled.</summary>
        public int Enrolled { get; set; }

        /// <summary>Gets or sets the number of grades entered.</summary>
        public int GradesEntered { get; set; }

        /// <summary>Gets or sets a value indicating whether the grades are handed in.</summary>
        public bool Submitted { get; set; }
    }

    /// <summary>
    /// One course with the caller's permissions.
    /// </summary>
    public class CourseResult: CourseBaseResult
    {
        /// <summary>Gets or sets the name of the academic year.</summary>
        public string AcademicYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the term.</summary>
        public byte Term { get; set; }

        /// <summary>Gets or sets when the grades were handed in, or null.</summary>
        public DateTime? GradesSubmittedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the grades can still change (the semester is not locked).</summary>
        public bool CanEdit { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may enroll and remove seminarians.</summary>
        public bool CanAdminister { get; set; }
    }

    /// <summary>
    /// The grade columns an enrollment and a transcript line share.
    /// </summary>
    public class GradeBaseResult
    {
        /// <summary>Gets or sets the scale grade, or null.</summary>
        public string? Grade { get; set; }

        /// <summary>Gets or sets Pass (1) or Fail (2), or null.</summary>
        public byte? PassFail { get; set; }

        /// <summary>Gets or sets Incomplete (1) or Withdrawn (2), or null.</summary>
        public byte? SpecialGrade { get; set; }

        /// <summary>Gets or sets the credits earned (set when the semester is locked), or null.</summary>
        public decimal? CreditsEarned { get; set; }
    }

    /// <summary>
    /// One enrolled seminarian and his grade.
    /// </summary>
    public class EnrollmentResult: GradeBaseResult
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets his year level, or null.</summary>
        public string? YearLevel { get; set; }

        /// <summary>Gets or sets the scale grade's identifier, or null.</summary>
        public int? GradeScaleId { get; set; }

        /// <summary>Gets or sets the teacher's comment, or null.</summary>
        public string? Comment { get; set; }

        /// <summary>Gets or sets when the grade was last set, or null.</summary>
        public DateTime? GradedAt { get; set; }
    }

    /// <summary>
    /// One course page: the outcome, the course and its seminarians.
    /// </summary>
    public class CourseDetailResult
    {
        /// <summary>Gets or sets the outcome: 1 found, -6 not found, -38 not the caller's course.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the course, or null when it is refused.</summary>
        public CourseResult? Course { get; set; }

        /// <summary>Gets or sets the enrolled seminarians.</summary>
        public List<EnrollmentResult> Enrollments { get; set; } = [];
    }

    /// <summary>
    /// A course with missing grades (Lock Semester preview).
    /// </summary>
    public class MissingGradesResult
    {
        /// <summary>Gets or sets the course.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of missing grades.</summary>
        public int Missing { get; set; }
    }

    /// <summary>
    /// The columns of a seminarian's credits the transcripts list and the transcript share.
    /// </summary>
    public class SeminarianCreditsResult
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of his current stage, or null.</summary>
        public string? StageName { get; set; }

        /// <summary>Gets or sets his current year level, or null.</summary>
        public string? YearLevel { get; set; }

        /// <summary>Gets or sets the philosophy credits earned.</summary>
        public decimal PhilosophyCredits { get; set; }

        /// <summary>Gets or sets the undergraduate theology credits earned.</summary>
        public decimal TheologyCredits { get; set; }

        /// <summary>Gets or sets all the credits earned.</summary>
        public decimal TotalCredits { get; set; }
    }

    /// <summary>
    /// One row of the transcripts list.
    /// </summary>
    public class TranscriptListResult: SeminarianCreditsResult
    {
        /// <summary>Gets or sets the status of the seminarian.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the theology prerequisites are met.</summary>
        public bool PrerequisitesMet { get; set; }

        /// <summary>Gets or sets the last release, or null.</summary>
        public DateTime? LastReleasedAt { get; set; }
    }

    /// <summary>
    /// The header of a transcript.
    /// </summary>
    public class TranscriptHeaderResult: SeminarianCreditsResult
    {
        /// <summary>Gets or sets the number (SEM-00001).</summary>
        public string SeminarianNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the seminary's name.</summary>
        public string SeminaryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the consent form: 0 Not Signed, 1 Signed, 2 Revoked.</summary>
        public byte ConsentStatus { get; set; }

        /// <summary>Gets or sets the philosophy credits needed.</summary>
        public decimal PhilosophyNeeded { get; set; }

        /// <summary>Gets or sets the undergraduate theology credits needed.</summary>
        public decimal TheologyNeeded { get; set; }
    }

    /// <summary>
    /// One locked result on a transcript.
    /// </summary>
    public class TranscriptLineResult: GradeBaseResult
    {
        /// <summary>Gets or sets the semester.</summary>
        public int SemesterId { get; set; }

        /// <summary>Gets or sets the name of the academic year.</summary>
        public string AcademicYear { get; set; } = string.Empty;

        /// <summary>Gets or sets the term.</summary>
        public byte Term { get; set; }

        /// <summary>Gets or sets the course code.</summary>
        public string CourseCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the course area.</summary>
        public string AreaName { get; set; } = string.Empty;

        /// <summary>Gets or sets the credit category of the area, or null.</summary>
        public byte? CreditCategory { get; set; }

        /// <summary>Gets or sets the credit hours of the course.</summary>
        public decimal CreditHours { get; set; }
    }

    /// <summary>
    /// One release of a transcript.
    /// </summary>
    public class TranscriptReleaseResult
    {
        /// <summary>Gets or sets when it was released.</summary>
        public DateTime ReleasedAt { get; set; }

        /// <summary>Gets or sets the academic year it covered, or null for the whole transcript.</summary>
        public string? AcademicYear { get; set; }

        /// <summary>Gets or sets who released it.</summary>
        public string? ReleasedBy { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// One transcript: the outcome, the header, the locked results and the releases.
    /// </summary>
    public class TranscriptResult
    {
        /// <summary>Gets or sets the outcome: 1 found, -6 not found, -21 not an Admin.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the header, or null when it is refused.</summary>
        public TranscriptHeaderResult? Header { get; set; }

        /// <summary>Gets or sets the locked results, by semester.</summary>
        public List<TranscriptLineResult> Lines { get; set; } = [];

        /// <summary>Gets or sets the releases, newest first.</summary>
        public List<TranscriptReleaseResult> Releases { get; set; } = [];
    }
}
