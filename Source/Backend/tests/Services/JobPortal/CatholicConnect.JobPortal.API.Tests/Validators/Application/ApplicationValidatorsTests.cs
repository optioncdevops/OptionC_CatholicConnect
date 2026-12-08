namespace CatholicConnect.JobPortal.API.Tests.Validators.Application
{
    /// <summary>
    /// Tests for the apply, "I applied" and My Applications validators (PHASE.md D4-8 to D4-10): valid inputs pass, and each shape rule refuses its own bad value
    /// with its catalog message. The size, the type by content and the rules of the job are the service's and the procedure's checks.
    /// </summary>
    public class ApplicationValidatorsTests
    {
        /// <summary>Builds an uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length in bytes.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name, int length = 8)
        {
            return new FormFile(new MemoryStream(new byte[length]), 0, length, "file", name);
        }

        /// <summary>Validates an apply input and returns the error messages.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(ApplyDTO input)
        {
            return [.. new ApplyDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void Apply_ValidShapes_AreValid()
        {
            Assert.Empty(ErrorsOf(new ApplyDTO { JobId = 3 }));
            Assert.Empty(ErrorsOf(new ApplyDTO
            {
                JobId = 3,
                ResumeId = 4,
                CoverLetter = "Dear team",
                Answers = """[{"questionId":1,"value":"Yes","optionIds":[]},{"questionId":2,"value":null,"optionIds":[5,6]}]""",
                AnswerFiles = [Upload("certificate.pdf")],
                AnswerFileQuestionIds = [3]
            }));
            Assert.Empty(ErrorsOf(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf") }));
        }

        [Fact]
        public void Apply_NoJob_IsRefused()
        {
            Assert.Equal([JobPortalMessages.JobIdRequired], ErrorsOf(new ApplyDTO()));
        }

        [Fact]
        public void Apply_ResumeChoice_IsChecked()
        {
            Assert.Equal([JobPortalMessages.ApplyResumeChoiceInvalid], ErrorsOf(new ApplyDTO { JobId = 3, ResumeId = 4, ResumeFile = Upload("cv.pdf") }));
            Assert.Equal([JobPortalMessages.ApplyResumeChoiceInvalid], ErrorsOf(new ApplyDTO { JobId = 3, ResumeId = 0 }));
            Assert.Equal([JobPortalMessages.ResumeFileRequired], ErrorsOf(new ApplyDTO { JobId = 3, ResumeFile = Upload("cv.pdf", 0) }));
            Assert.Equal([JobPortalMessages.ApplyFileNameInvalid], ErrorsOf(new ApplyDTO { JobId = 3, ResumeFile = Upload(new string('a', ApplicationLimits.FileDisplayNameMaxLength) + ".pdf") }));
        }

        [Fact]
        public void Apply_CoverLetterTooLong_IsRefused()
        {
            Assert.Equal([JobPortalMessages.CoverLetterTooLong], ErrorsOf(new ApplyDTO { JobId = 3, CoverLetter = new string('a', ApplicationLimits.CoverLetterMaxLength + 1) }));
            Assert.Empty(ErrorsOf(new ApplyDTO { JobId = 3, CoverLetter = "  " + new string('a', ApplicationLimits.CoverLetterMaxLength) + "  " }));
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("""{"questionId":1}""")]
        [InlineData("""[null]""")]
        [InlineData("""[{"questionId":0,"value":"x"}]""")]
        [InlineData("""[{"questionId":1,"value":"x"},{"questionId":1,"value":"y"}]""")]
        [InlineData("""[{"questionId":1,"optionIds":[2,2]}]""")]
        [InlineData("""[{"questionId":1,"optionIds":[0]}]""")]
        [InlineData("""[{"questionId":3,"value":"x"}]""")]
        public void Apply_BadAnswers_AreRefused(string answers)
        {
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, Answers = answers, AnswerFiles = [Upload("a.pdf")], AnswerFileQuestionIds = [3] }));
        }

        [Fact]
        public void Apply_AnswerTooLongOrTooMany_IsRefused()
        {
            string longValue = $$"""[{"questionId":1,"value":"{{new string('a', ApplicationLimits.AnswerMaxLength + 1)}}"}]""";
            string tooMany = "[" + string.Join(',', Enumerable.Range(1, ApplicationLimits.AnswersMax + 1).Select(id => $$"""{"questionId":{{id}},"value":"x"}""")) + "]";

            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, Answers = longValue }));
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, Answers = tooMany }));
        }

        [Fact]
        public void Apply_FileAnswersWithoutMatchingIds_AreRefused()
        {
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, AnswerFiles = [Upload("a.pdf")] }));
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, AnswerFiles = [Upload("a.pdf"), Upload("b.pdf")], AnswerFileQuestionIds = [3, 3] }));
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, AnswerFiles = [Upload("a.pdf", 0)], AnswerFileQuestionIds = [3] }));
            Assert.Equal([JobPortalMessages.ApplyAnswersInvalid], ErrorsOf(new ApplyDTO { JobId = 3, AnswerFileQuestionIds = [3] }));
        }

        [Fact]
        public void MarkExternalApplied_NeedsAJob()
        {
            Assert.True(new MarkExternalAppliedDTOValidator().Validate(new MarkExternalAppliedDTO { JobId = 2, Applied = true }).IsValid);
            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(new MarkExternalAppliedDTOValidator().Validate(new MarkExternalAppliedDTO()).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        public void MyApplications_StatusOutOfRange_IsRefused(int status)
        {
            Assert.Equal(JobPortalMessages.ApplicationStatusInvalid, Assert.Single(new MyApplicationsQueryDTOValidator().Validate(new MyApplicationsQueryDTO { Status = status }).Errors).ErrorMessage);
        }

        [Fact]
        public void MyApplications_ValidAndPageTooLarge()
        {
            Assert.True(new MyApplicationsQueryDTOValidator().Validate(new MyApplicationsQueryDTO { Status = (int)ApplicationStatus.Withdrawn, PageSize = 50 }).IsValid);
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(new MyApplicationsQueryDTOValidator().Validate(new MyApplicationsQueryDTO { PageSize = 51 }).Errors).ErrorMessage);
        }

        [Fact]
        public void MyApplications_SharedPagingRules_AreIncluded()
        {
            var validator = new MyApplicationsQueryDTOValidator();

            Assert.Equal(ValidationMessages.PageSizeInvalid, Assert.Single(validator.Validate(new MyApplicationsQueryDTO { PageSize = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new MyApplicationsQueryDTO { PageNumber = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(validator.Validate(new MyApplicationsQueryDTO { SortBy = "1" }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(validator.Validate(new MyApplicationsQueryDTO { Search = new string('a', Paging.MaxSearchLength + 1) }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("Mornings suit me", true)]
        [InlineData("Mon\r\nTue", true)]
        [InlineData(null, false)]
        [InlineData("  ", false)]
        [InlineData("a\u0003", false)]
        public void InterviewAnswer_NoteOneTo500PlainText(string? note, bool valid)
        {
            var result = new InterviewAnswerDTOValidator().Validate(new InterviewAnswerDTO { InterviewId = 4, Note = note });

            Assert.Equal(valid, result.IsValid);
            Assert.True(valid || result.Errors.TrueForAll(error => error.ErrorMessage == JobPortalMessages.AnswerNoteInvalid));
        }

        [Fact]
        public void InterviewAnswer_LengthAndInterview()
        {
            var validator = new InterviewAnswerDTOValidator();
            Assert.True(validator.Validate(new InterviewAnswerDTO { InterviewId = 4, Note = new string('n', 500) }).IsValid);
            Assert.Equal(JobPortalMessages.AnswerNoteInvalid, Assert.Single(validator.Validate(new InterviewAnswerDTO { InterviewId = 4, Note = new string('n', 501) }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.InterviewIdRequired, Assert.Single(validator.Validate(new InterviewAnswerDTO { Note = "x" }).Errors).ErrorMessage);
        }
    }
}
