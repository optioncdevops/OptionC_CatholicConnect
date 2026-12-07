namespace CatholicConnect.Seminary.API.Validators.Academics
{
    /// <summary>
    /// FluentValidation validator for CourseQueryDTO (the courses list): the paging, search and sort of PagedQueryDTO (Code, Title, Faculty) and a semester.
    /// </summary>
    public class CourseQueryDTOValidator: AbstractValidator<CourseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CourseQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.SemesterId).GreaterThan(0).WithMessage(SeminaryMessages.SemesterRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for TranscriptQueryDTO (the transcripts list): the paging, search and sort of PagedQueryDTO (Name, Credits, LastRelease).
    /// </summary>
    public class TranscriptQueryDTOValidator: AbstractValidator<TranscriptQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public TranscriptQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SemesterDTO (Set Up Semester): an academic year, a term of 1 to 4 and an end not before the start.
    /// </summary>
    public class SemesterDTOValidator: AbstractValidator<SemesterDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SemesterDTOValidator()
        {
            RuleFor(input => input.AcademicYearId).GreaterThan(0).WithMessage(SeminaryMessages.AcademicYearRequired);
            RuleFor(input => input.Term).InclusiveBetween((byte)AcademicsLimits.TermFirst, (byte)AcademicsLimits.TermLast).WithMessage(SeminaryMessages.TermInvalid);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(SeminaryMessages.EndBeforeStart).When(input => input.StartDate.HasValue && input.EndDate.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CourseDTO (Add Course): a semester, a code of at most 20 and a title of at most 200 characters, an area, credit hours of 0 to 99.9, a grading mode of
    /// 1 or 2 and a positive Faculty member when given.
    /// </summary>
    public class CourseDTOValidator: AbstractValidator<CourseDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public CourseDTOValidator()
        {
            RuleFor(input => input.SemesterId).GreaterThan(0).WithMessage(SeminaryMessages.SemesterRequired);
            RuleFor(input => input.CourseCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(SeminaryMessages.CourseCodeRequired).MaximumLength(AcademicsLimits.CourseCodeMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(SeminaryMessages.CourseTitleRequired).MaximumLength(AcademicsLimits.CourseTitleMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AreaId).GreaterThan(0).WithMessage(SeminaryMessages.AreaRequired);
            RuleFor(input => input.CreditHours).InclusiveBetween(0m, (decimal)AcademicsLimits.CreditHoursMax).WithMessage(SeminaryMessages.CreditHoursInvalid);
            RuleFor(input => input.GradingMode).InclusiveBetween((byte)AcademicsLimits.GradingScale, (byte)AcademicsLimits.GradingPassFail).WithMessage(SeminaryMessages.GradingModeInvalid);
            RuleFor(input => input.FacultyStaffId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.FacultyStaffId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for UpdateCourseDTO (Edit Course): the rules of CourseDTOValidator and a course.
    /// </summary>
    public class UpdateCourseDTOValidator: AbstractValidator<UpdateCourseDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public UpdateCourseDTOValidator()
        {
            Include(new CourseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CourseRefDTO: a course.
    /// </summary>
    public class CourseRefDTOValidator: AbstractValidator<CourseRefDTO>
    {
        /// <summary>
        /// Declares the rules of the reference.
        /// </summary>
        public CourseRefDTOValidator()
        {
            RuleFor(input => input.CourseId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for EnrollDTO (Enroll Seminarians): a course and either a year level or 1 to 500 picked seminarians with positive ids.
    /// </summary>
    public class EnrollDTOValidator: AbstractValidator<EnrollDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public EnrollDTOValidator()
        {
            Include(new CourseRefDTOValidator());
            RuleFor(input => input.YearLevelId).GreaterThan(0).WithMessage(SeminaryMessages.YearLevelRequired).When(input => input.YearLevelId.HasValue);
            RuleFor(input => input.SeminarianIds).NotEmpty().WithMessage(SeminaryMessages.EnrollChoiceRequired)
                .Must(ids => ids.Count <= AcademicsLimits.BatchMaxCount).WithMessage(SeminaryMessages.TooManyPicked)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(SeminaryMessages.RecordRequired)
                .When(input => !input.YearLevelId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for GradeEntryDTO (one grade): a seminarian, at most one of a scale grade, Pass/Fail (1 or 2) and a special grade (1 or 2), and a comment of at most 500
    /// characters. Whether the grade fits the course's mode and the seminary's scale is decided by the procedure.
    /// </summary>
    public class GradeEntryDTOValidator: AbstractValidator<GradeEntryDTO>
    {
        /// <summary>
        /// Declares the rules of one grade.
        /// </summary>
        public GradeEntryDTOValidator()
        {
            RuleFor(entry => entry.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(entry => entry).Must(entry => (entry.GradeScaleId.HasValue ? 1 : 0) + (entry.PassFail.HasValue ? 1 : 0) + (entry.SpecialGrade.HasValue ? 1 : 0) <= 1)
                .WithName(nameof(GradeEntryDTO.GradeScaleId)).WithMessage(SeminaryMessages.GradeEntryInvalid);
            RuleFor(entry => entry.GradeScaleId).GreaterThan(0).WithMessage(SeminaryMessages.GradeEntryInvalid).When(entry => entry.GradeScaleId.HasValue);
            RuleFor(entry => entry.PassFail).InclusiveBetween((byte)AcademicsLimits.PassFailFirst, (byte)AcademicsLimits.PassFailLast).WithMessage(SeminaryMessages.GradeEntryInvalid).When(entry => entry.PassFail.HasValue);
            RuleFor(entry => entry.SpecialGrade).InclusiveBetween((byte)AcademicsLimits.SpecialGradeFirst, (byte)AcademicsLimits.SpecialGradeLast).WithMessage(SeminaryMessages.GradeEntryInvalid).When(entry => entry.SpecialGrade.HasValue);
            RuleFor(entry => entry.Comment).MaximumLength(AcademicsLimits.GradeCommentMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for GradesDTO (Save Grades, Submit Grades): a course and 1 to 500 grades, each by GradeEntryDTOValidator.
    /// </summary>
    public class GradesDTOValidator: AbstractValidator<GradesDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public GradesDTOValidator()
        {
            Include(new CourseRefDTOValidator());
            RuleFor(input => input.Grades).NotEmpty().WithMessage(SeminaryMessages.GradesRequired)
                .Must(rows => rows.Count <= AcademicsLimits.BatchMaxCount).WithMessage(SeminaryMessages.TooManyPicked);
            RuleForEach(input => input.Grades).SetValidator(new GradeEntryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for LockSemesterDTO (Lock Semester): a semester.
    /// </summary>
    public class LockSemesterDTOValidator: AbstractValidator<LockSemesterDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public LockSemesterDTOValidator()
        {
            RuleFor(input => input.SemesterId).GreaterThan(0).WithMessage(SeminaryMessages.SemesterRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for TranscriptReleaseDTO (Release Transcript): a seminarian, a positive academic year when given and a note of at most 500 characters.
    /// </summary>
    public class TranscriptReleaseDTOValidator: AbstractValidator<TranscriptReleaseDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public TranscriptReleaseDTOValidator()
        {
            RuleFor(input => input.SeminarianId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired);
            RuleFor(input => input.AcademicYearId).GreaterThan(0).WithMessage(SeminaryMessages.AcademicYearRequired).When(input => input.AcademicYearId.HasValue);
            RuleFor(input => input.Note).MaximumLength(AcademicsLimits.ReleaseNoteMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
        }
    }
}
