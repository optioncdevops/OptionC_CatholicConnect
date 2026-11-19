namespace CatholicConnect.Event.API.Tests.Validators.Survey
{
    /// <summary>
    /// Tests for the survey validators (decisions P9-3, P9-4, P9-6, P9-9 and P9-13): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class SurveyValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 1, 2];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2];

        private static SurveyDTO Valid()
        {
            return new SurveyDTO
            {
                Title = "Feedback",
                EventId = 3,
                Audience = SurveyLimits.AudienceParticipants,
                Status = SurveyLimits.StatusDraft,
                Questions =
                [
                    new SurveyQuestionDTO { Text = "How was it?", QuestionType = SurveyLimits.QuestionText },
                    new SurveyQuestionDTO { Text = "Rate it", QuestionType = SurveyLimits.QuestionSingleChoice, Options = [new SurveyOptionDTO { Text = "Good" }, new SurveyOptionDTO { Text = "Bad" }] }
                ]
            };
        }

        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static SurveyImageDTO Image(byte[] bytes, string name, long? length = null)
        {
            return new SurveyImageDTO { File = new FormFile(new MemoryStream(bytes), 0, length ?? bytes.Length, "file", name) };
        }

        [Fact]
        public void Survey_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyDTOValidator(), Valid()));
        }

        [Fact]
        public void Survey_DefaultSurveyAndStaffAudience_HasNoError()
        {
            var input = Valid();
            input.EventId = null;
            input.Audience = SurveyLimits.AudienceStaff;

            Assert.Empty(Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Survey_TitleMissing_FailsWithTitleRequired(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([EventMessages.SurveyTitleRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Survey_TitleOf101_FailsWithTitleRequired()
        {
            var input = Valid();
            input.Title = new string('t', SurveyLimits.TitleMaxLength + 1);

            Assert.Equal([EventMessages.SurveyTitleRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Survey_TitleOf100_HasNoError()
        {
            var input = Valid();
            input.Title = new string('t', SurveyLimits.TitleMaxLength);

            Assert.Empty(Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(4)]
        public void Survey_AudienceNotParticipantsOrStaff_FailsWithAudienceInvalid(int audience)
        {
            var input = Valid();
            input.Audience = audience;

            Assert.Equal([EventMessages.SurveyAudienceInvalid], Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Survey_StatusOutOfRange_FailsWithStatusInvalid(int status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Equal([EventMessages.SurveyStatusInvalid], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Survey_NoQuestion_FailsWithQuestionsRequired()
        {
            var input = Valid();
            input.Questions = [];

            Assert.Equal([EventMessages.SurveyQuestionsRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Survey_FiftyOneQuestions_FailsWithQuestionsRequired()
        {
            var input = Valid();
            input.Questions = [.. Enumerable.Range(1, SurveyLimits.QuestionsMax + 1).Select(number => new SurveyQuestionDTO { Text = $"Question {number}", QuestionType = SurveyLimits.QuestionText })];

            Assert.Equal([EventMessages.SurveyQuestionsRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Survey_FiftyQuestions_HasNoError()
        {
            var input = Valid();
            input.Questions = [.. Enumerable.Range(1, SurveyLimits.QuestionsMax).Select(number => new SurveyQuestionDTO { Text = $"Question {number}", QuestionType = SurveyLimits.QuestionText })];

            Assert.Empty(Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Question_TextMissing_FailsWithQuestionTextRequired()
        {
            var input = Valid();
            input.Questions[0].Text = string.Empty;

            Assert.Equal([EventMessages.SurveyQuestionTextRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Question_TextOf201_FailsWithQuestionTextRequired()
        {
            var input = Valid();
            input.Questions[0].Text = new string('q', SurveyLimits.QuestionTextMaxLength + 1);

            Assert.Equal([EventMessages.SurveyQuestionTextRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Question_TypeOutOfRange_FailsWithQuestionTypeInvalid(int type)
        {
            var input = Valid();
            input.Questions[0].QuestionType = type;

            Assert.Equal([EventMessages.SurveyQuestionTypeInvalid], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Question_TextQuestionWithOptions_FailsWithTextQuestionOptions()
        {
            var input = Valid();
            input.Questions[0].Options = [new SurveyOptionDTO { Text = "Yes" }, new SurveyOptionDTO { Text = "No" }];

            Assert.Equal([EventMessages.SurveyTextQuestionOptions], Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(21)]
        public void Question_ChoiceQuestionWithTheWrongNumberOfOptions_FailsWithOptionsInvalid(int count)
        {
            var input = Valid();
            input.Questions[1].Options = [.. Enumerable.Range(1, count).Select(number => new SurveyOptionDTO { Text = $"Option {number}" })];

            Assert.Equal([EventMessages.SurveyOptionsInvalid], Messages(new SurveyDTOValidator(), input));
        }

        [Theory]
        [InlineData(2)]
        [InlineData(20)]
        public void Question_ChoiceQuestionWithTwoToTwentyOptions_HasNoError(int count)
        {
            var input = Valid();
            input.Questions[1].QuestionType = SurveyLimits.QuestionMultipleChoice;
            input.Questions[1].Options = [.. Enumerable.Range(1, count).Select(number => new SurveyOptionDTO { Text = $"Option {number}" })];

            Assert.Empty(Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Question_SameOptionInAnotherLetterCase_FailsWithOptionExists()
        {
            var input = Valid();
            input.Questions[1].Options = [new SurveyOptionDTO { Text = "Good" }, new SurveyOptionDTO { Text = " good " }];

            Assert.Equal([EventMessages.SurveyOptionExists], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Question_SameOptionTextInTwoQuestions_HasNoError()
        {
            var input = Valid();
            input.Questions.Add(new SurveyQuestionDTO { Text = "Again", QuestionType = SurveyLimits.QuestionSingleChoice, Options = [new SurveyOptionDTO { Text = "Good" }, new SurveyOptionDTO { Text = "Bad" }] });

            Assert.Empty(Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Option_TextMissing_FailsWithOptionTextRequired()
        {
            var input = Valid();
            input.Questions[1].Options[0].Text = string.Empty;

            Assert.Contains(EventMessages.SurveyOptionTextRequired, Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Option_TextOf101_FailsWithOptionTextRequired()
        {
            var input = Valid();
            input.Questions[1].Options[0].Text = new string('o', SurveyLimits.OptionTextMaxLength + 1);

            Assert.Equal([EventMessages.SurveyOptionTextRequired], Messages(new SurveyDTOValidator(), input));
        }

        [Fact]
        public void Status_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyStatusDTOValidator(), new SurveyStatusDTO { Id = 4, Status = SurveyLimits.StatusClosed }));
        }

        [Fact]
        public void Status_NoSurvey_FailsWithSurveyRequired()
        {
            Assert.Equal([EventMessages.SurveyIdRequired], Messages(new SurveyStatusDTOValidator(), new SurveyStatusDTO { Id = 0, Status = SurveyLimits.StatusClosed }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Status_OutOfRange_FailsWithStatusInvalid(int status)
        {
            Assert.Equal([EventMessages.SurveyStatusInvalid], Messages(new SurveyStatusDTOValidator(), new SurveyStatusDTO { Id = 4, Status = status }));
        }

        [Theory]
        [InlineData("cover.png")]
        [InlineData("cover.PNG")]
        public void Image_PngWithPngExtension_HasNoError(string name)
        {
            Assert.Empty(Messages(new SurveyImageDTOValidator(), Image(_png, name)));
        }

        [Theory]
        [InlineData("cover.jpg")]
        [InlineData("cover.jpeg")]
        public void Image_JpegWithJpegExtension_HasNoError(string name)
        {
            Assert.Empty(Messages(new SurveyImageDTOValidator(), Image(_jpeg, name)));
        }

        [Fact]
        public void Image_NoFile_FailsWithImageRequired()
        {
            Assert.Equal([EventMessages.SurveyImageRequired], Messages(new SurveyImageDTOValidator(), new SurveyImageDTO()));
        }

        [Fact]
        public void Image_LargerThanOneMegabyte_FailsWithImageTooLarge()
        {
            Assert.Equal([EventMessages.SurveyImageTooLarge], Messages(new SurveyImageDTOValidator(), Image(_png, "cover.png", SurveyLimits.ImageMaxBytes + 1)));
        }

        [Fact]
        public void Image_NameOf101Characters_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.SurveyImageNameTooLong], Messages(new SurveyImageDTOValidator(), Image(_png, new string('n', 97) + ".png")));
        }

        [Theory]
        [InlineData("cover.gif")]
        [InlineData("cover.png.exe")]
        [InlineData("cover")]
        public void Image_PngBytesWithAnotherExtension_FailsWithInvalidType(string name)
        {
            Assert.Equal([EventMessages.SurveyImageInvalidType], Messages(new SurveyImageDTOValidator(), Image(_png, name)));
        }

        [Fact]
        public void Image_ExecutableBytesNamedPng_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.SurveyImageInvalidType], Messages(new SurveyImageDTOValidator(), Image([0x4D, 0x5A, 0x90, 0x00], "cover.png")));
        }

        [Fact]
        public void Share_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1, 2, 3], Subject = "Please answer", Message = "Thank you for coming." }));
        }

        [Fact]
        public void Share_TwoHundredAttendees_HasNoError()
        {
            Assert.Empty(Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [.. Enumerable.Range(1, SurveyLimits.ShareAttendeesMax)], Subject = "s", Message = "m" }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(201)]
        public void Share_WrongNumberOfAttendees_FailsWithAttendeesInvalid(int count)
        {
            Assert.Equal([EventMessages.SurveyShareAttendeesInvalid], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [.. Enumerable.Range(1, count)], Subject = "s", Message = "m" }));
        }

        [Fact]
        public void Share_SameAttendeeTwice_FailsWithAttendeesInvalid()
        {
            Assert.Equal([EventMessages.SurveyShareAttendeesInvalid], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1, 1], Subject = "s", Message = "m" }));
        }

        [Fact]
        public void Share_AttendeeIdNotPositive_FailsWithAttendeesInvalid()
        {
            Assert.Equal([EventMessages.SurveyShareAttendeesInvalid], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1, 0], Subject = "s", Message = "m" }));
        }

        [Fact]
        public void Share_SubjectMissing_FailsWithSubjectRequired()
        {
            Assert.Equal([EventMessages.SurveyShareSubjectRequired], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1], Subject = " ", Message = "m" }));
        }

        [Fact]
        public void Share_SubjectOf151_FailsWithSubjectRequired()
        {
            Assert.Equal([EventMessages.SurveyShareSubjectRequired], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1], Subject = new string('s', SurveyLimits.SubjectMaxLength + 1), Message = "m" }));
        }

        [Fact]
        public void Share_MessageMissing_FailsWithMessageRequired()
        {
            Assert.Equal([EventMessages.SurveyShareMessageRequired], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1], Subject = "s", Message = string.Empty }));
        }

        [Fact]
        public void Share_MessageOf2001_FailsWithMessageRequired()
        {
            Assert.Equal([EventMessages.SurveyShareMessageRequired], Messages(new SurveyShareDTOValidator(), new SurveyShareDTO { AttendeeIds = [1], Subject = "s", Message = new string('m', SurveyLimits.MessageMaxLength + 1) }));
        }

        [Fact]
        public void Answers_Valid_HasNoError()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = "Good" }, new SurveyAnswerDTO { QuestionId = 2, OptionIds = [5, 6] }] };

            Assert.Empty(Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_Empty_HasNoError()
        {
            Assert.Empty(Messages(new SurveyAnswersDTOValidator(), new SurveyAnswersDTO()));
        }

        [Fact]
        public void Answers_FiftyOne_FailsWithAnswersInvalid()
        {
            var input = new SurveyAnswersDTO { Answers = [.. Enumerable.Range(1, SurveyLimits.AnswersMax + 1).Select(number => new SurveyAnswerDTO { QuestionId = number })] };

            Assert.Equal([EventMessages.SurveyAnswersInvalid], Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_QuestionNotGiven_FailsWithAnswersInvalid()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 0, AnswerText = "x" }] };

            Assert.Equal([EventMessages.SurveyAnswersInvalid], Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_MoreThanTwentyOptions_FailsWithAnswersInvalid()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, OptionIds = [.. Enumerable.Range(1, SurveyLimits.OptionsMax + 1)] }] };

            Assert.Equal([EventMessages.SurveyAnswersInvalid], Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_OptionIdNotPositive_FailsWithAnswersInvalid()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, OptionIds = [0] }] };

            Assert.Equal([EventMessages.SurveyAnswersInvalid], Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_TextOf1000_HasNoError()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = new string('a', SurveyLimits.AnswerTextMaxLength) }] };

            Assert.Empty(Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Answers_TextOf1001_FailsWithAnswerTooLong()
        {
            var input = new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, AnswerText = new string('a', SurveyLimits.AnswerTextMaxLength + 1) }] };

            Assert.Equal([EventMessages.SurveyAnswerTooLong], Messages(new SurveyAnswersDTOValidator(), input));
        }

        [Fact]
        public void Query_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyQueryDTOValidator(), new SurveyQueryDTO { EventScope = SurveyLimits.ScopeDefault, Audience = SurveyLimits.AudienceStaff, PageNumber = 2, PageSize = 20 }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Query_ScopeOutOfRange_FailsWithScopeInvalid(int scope)
        {
            Assert.Equal([EventMessages.SurveyScopeInvalid], Messages(new SurveyQueryDTOValidator(), new SurveyQueryDTO { EventScope = scope }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void Query_AudienceNotParticipantsOrStaff_FailsWithAudienceInvalid(int audience)
        {
            Assert.Equal([EventMessages.SurveyAudienceInvalid], Messages(new SurveyQueryDTOValidator(), new SurveyQueryDTO { Audience = audience }));
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.NotEmpty(Messages(new SurveyQueryDTOValidator(), new SurveyQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
        }

        [Fact]
        public void TextAnswerQuery_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyTextAnswerQueryDTOValidator(), new SurveyTextAnswerQueryDTO { Id = 4, QuestionId = 7 }));
        }

        [Fact]
        public void TextAnswerQuery_SurveyAndQuestionMissing_FailsWithBothMessages()
        {
            Assert.Equal([EventMessages.SurveyIdRequired, EventMessages.SurveyQuestionRequired], Messages(new SurveyTextAnswerQueryDTOValidator(), new SurveyTextAnswerQueryDTO()));
        }

        [Fact]
        public void PendingQuery_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyPendingQueryDTOValidator(), new SurveyPendingQueryDTO { Id = 4 }));
        }

        [Fact]
        public void PendingQuery_SurveyMissing_FailsWithSurveyRequired()
        {
            Assert.Equal([EventMessages.SurveyIdRequired], Messages(new SurveyPendingQueryDTOValidator(), new SurveyPendingQueryDTO()));
        }

        [Fact]
        public void RespondentQuery_Valid_HasNoError()
        {
            Assert.Empty(Messages(new SurveyRespondentQueryDTOValidator(), new SurveyRespondentQueryDTO { Id = 4 }));
        }

        [Fact]
        public void RespondentQuery_SurveyMissing_FailsWithSurveyRequired()
        {
            Assert.Equal([EventMessages.SurveyIdRequired], Messages(new SurveyRespondentQueryDTOValidator(), new SurveyRespondentQueryDTO()));
        }
    }
}
