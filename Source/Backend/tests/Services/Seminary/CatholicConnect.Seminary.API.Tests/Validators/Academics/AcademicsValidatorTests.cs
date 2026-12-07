namespace CatholicConnect.Seminary.API.Tests.Validators.Academics
{
    /// <summary>
    /// Tests for the Academics validators: every rule fails with its message and a valid form passes, for the course and transcript queries, the semester, the course (add and edit), the
    /// enrollment, one grade and the grades, the lock and the transcript release.
    /// </summary>
    public class AcademicsValidatorTests
    {
        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        private static CourseDTO ValidCourse()
        {
            return new CourseDTO { SemesterId = 2, CourseCode = "PHL101", Title = "Logic", AreaId = 5, CreditHours = 3, GradingMode = 1, FacultyStaffId = 8 };
        }

        [Fact]
        public void CourseQuery_NoSemester_IsRefused()
        {
            Assert.Contains(SeminaryMessages.SemesterRequired, Messages(new CourseQueryDTOValidator(), new CourseQueryDTO()));
            Assert.Empty(Messages(new CourseQueryDTOValidator(), new CourseQueryDTO { SemesterId = 2 }));
        }

        [Fact]
        public void TranscriptQuery_Default_Passes()
        {
            Assert.Empty(Messages(new TranscriptQueryDTOValidator(), new TranscriptQueryDTO()));
        }

        [Fact]
        public void Semester_BadFields_AreRefused()
        {
            var messages = Messages(new SemesterDTOValidator(), new SemesterDTO { Term = 5, StartDate = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc), EndDate = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc) }).ToList();

            Assert.Contains(SeminaryMessages.AcademicYearRequired, messages);
            Assert.Contains(SeminaryMessages.TermInvalid, messages);
            Assert.Contains(SeminaryMessages.EndBeforeStart, messages);
            Assert.Empty(Messages(new SemesterDTOValidator(), new SemesterDTO { AcademicYearId = 2, Term = 1 }));
        }

        [Fact]
        public void Course_ValidForm_Passes()
        {
            Assert.Empty(Messages(new CourseDTOValidator(), ValidCourse()));
        }

        [Fact]
        public void Course_MissingFields_AreRefused()
        {
            var messages = Messages(new CourseDTOValidator(), new CourseDTO { CourseCode = " ", Title = "", CreditHours = 100, GradingMode = 3, FacultyStaffId = 0 }).ToList();

            Assert.Contains(SeminaryMessages.SemesterRequired, messages);
            Assert.Contains(SeminaryMessages.CourseCodeRequired, messages);
            Assert.Contains(SeminaryMessages.CourseTitleRequired, messages);
            Assert.Contains(SeminaryMessages.AreaRequired, messages);
            Assert.Contains(SeminaryMessages.CreditHoursInvalid, messages);
            Assert.Contains(SeminaryMessages.GradingModeInvalid, messages);
            Assert.Contains(SeminaryMessages.RecordRequired, messages);
        }

        [Fact]
        public void Course_TextsTooLong_AreRefused()
        {
            var input = ValidCourse();
            input.CourseCode = new string('a', AcademicsLimits.CourseCodeMaxLength + 1);
            input.Title = new string('b', AcademicsLimits.CourseTitleMaxLength + 1);

            Assert.Equal(2, Messages(new CourseDTOValidator(), input).Count(message => message == SeminaryMessages.FieldTooLong));
        }

        [Fact]
        public void UpdateCourse_NoId_IsRefused()
        {
            var input = new UpdateCourseDTO { SemesterId = 2, CourseCode = "PHL101", Title = "Logic", AreaId = 5, CreditHours = 3, GradingMode = 2 };

            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new UpdateCourseDTOValidator(), input));
            input.Id = 7;
            Assert.Empty(Messages(new UpdateCourseDTOValidator(), input));
        }

        [Fact]
        public void Enroll_NoChoice_IsRefused()
        {
            var messages = Messages(new EnrollDTOValidator(), new EnrollDTO()).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.EnrollChoiceRequired, messages);
        }

        [Fact]
        public void Enroll_YearLevelOrPicked_Pass()
        {
            Assert.Empty(Messages(new EnrollDTOValidator(), new EnrollDTO { CourseId = 7, YearLevelId = 3 }));
            Assert.Empty(Messages(new EnrollDTOValidator(), new EnrollDTO { CourseId = 7, SeminarianIds = [4, 5] }));
        }

        [Fact]
        public void Enroll_TooManyOrBadIds_AreRefused()
        {
            Assert.Contains(SeminaryMessages.TooManyPicked, Messages(new EnrollDTOValidator(), new EnrollDTO { CourseId = 7, SeminarianIds = [.. Enumerable.Range(1, AcademicsLimits.BatchMaxCount + 1)] }));
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new EnrollDTOValidator(), new EnrollDTO { CourseId = 7, SeminarianIds = [0] }));
            Assert.Contains(SeminaryMessages.YearLevelRequired, Messages(new EnrollDTOValidator(), new EnrollDTO { CourseId = 7, YearLevelId = 0 }));
        }

        [Fact]
        public void Grade_TwoGradesOrOutOfRange_AreRefused()
        {
            Assert.Contains(SeminaryMessages.GradeEntryInvalid, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, GradeScaleId = 3, PassFail = 1 }));
            Assert.Contains(SeminaryMessages.GradeEntryInvalid, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, PassFail = 3 }));
            Assert.Contains(SeminaryMessages.GradeEntryInvalid, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, SpecialGrade = 3 }));
            Assert.Contains(SeminaryMessages.GradeEntryInvalid, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, GradeScaleId = 0 }));
        }

        [Fact]
        public void Grade_NoSeminarianOrLongComment_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO()));
            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, Comment = new string('a', AcademicsLimits.GradeCommentMaxLength + 1) }));
        }

        [Fact]
        public void Grade_OneGradeOrCleared_Passes()
        {
            Assert.Empty(Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4, GradeScaleId = 3, Comment = "Good work." }));
            Assert.Empty(Messages(new GradeEntryDTOValidator(), new GradeEntryDTO { SeminarianId = 4 }));
        }

        [Fact]
        public void Grades_EmptyOrTooMany_AreRefused()
        {
            Assert.Contains(SeminaryMessages.GradesRequired, Messages(new GradesDTOValidator(), new GradesDTO { CourseId = 7 }));
            Assert.Contains(SeminaryMessages.TooManyPicked, Messages(new GradesDTOValidator(), new GradesDTO { CourseId = 7, Grades = [.. Enumerable.Range(1, AcademicsLimits.BatchMaxCount + 1).Select(id => new GradeEntryDTO { SeminarianId = id })] }));
        }

        [Fact]
        public void Grades_BadRow_IsRefused()
        {
            Assert.Contains(SeminaryMessages.GradeEntryInvalid, Messages(new GradesDTOValidator(), new GradesDTO { CourseId = 7, Grades = [new GradeEntryDTO { SeminarianId = 4, PassFail = 9 }] }));
            Assert.Empty(Messages(new GradesDTOValidator(), new GradesDTO { CourseId = 7, Submit = true, Grades = [new GradeEntryDTO { SeminarianId = 4, PassFail = 1 }] }));
        }

        [Fact]
        public void Lock_NoSemester_IsRefused()
        {
            Assert.Contains(SeminaryMessages.SemesterRequired, Messages(new LockSemesterDTOValidator(), new LockSemesterDTO()));
            Assert.Empty(Messages(new LockSemesterDTOValidator(), new LockSemesterDTO { SemesterId = 2, MarkIncomplete = true }));
        }

        [Fact]
        public void Release_BadFields_AreRefused()
        {
            var messages = Messages(new TranscriptReleaseDTOValidator(), new TranscriptReleaseDTO { AcademicYearId = 0, Note = new string('a', AcademicsLimits.ReleaseNoteMaxLength + 1) }).ToList();

            Assert.Contains(SeminaryMessages.RecordRequired, messages);
            Assert.Contains(SeminaryMessages.AcademicYearRequired, messages);
            Assert.Contains(SeminaryMessages.FieldTooLong, messages);
            Assert.Empty(Messages(new TranscriptReleaseDTOValidator(), new TranscriptReleaseDTO { SeminarianId = 4, AcademicYearId = 2, Note = "For the bishop." }));
        }
    }
}
