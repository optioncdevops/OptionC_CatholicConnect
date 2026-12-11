namespace CatholicConnect.JobPortal.API.Tests.Validators.Job
{
    /// <summary>
    /// Builds the application forms the form and template validator tests send.
    /// </summary>
    public static class FormTestData
    {
        /// <summary>Builds a list of questions that passes every rule: a short text, a Yes / No with a screen-out No, and a single choice.</summary>
        /// <returns>The questions.</returns>
        public static List<FormQuestionDTO> ValidQuestions()
        {
            return
            [
                new FormQuestionDTO { Kind = (int)QuestionKind.ShortText, Text = "Why this parish?", HelpText = "A few lines.", IsRequired = true },
                new FormQuestionDTO { Kind = (int)QuestionKind.YesNo, Text = "Are you available on Sundays?", IsRequired = true, Options = [new FormOptionDTO { Text = "Yes" }, new FormOptionDTO { Text = "No", IsScreenOut = true }] },
                new FormQuestionDTO { Kind = (int)QuestionKind.SingleChoice, Text = "Which instrument?", Options = [new FormOptionDTO { Text = "Organ" }, new FormOptionDTO { Text = "Piano" }] }
            ];
        }

        /// <summary>Builds the options of a choice question with the given count.</summary>
        /// <param name="count">The number of options.</param>
        /// <returns>The options, "Option 1" and on.</returns>
        public static List<FormOptionDTO> Options(int count)
        {
            return [.. Enumerable.Range(1, count).Select(number => new FormOptionDTO { Text = $"Option {number}" })];
        }
    }

    /// <summary>
    /// Tests for the application form validators (JobFormDTOValidator with FormQuestionsDTOValidator and FormQuestionDTOValidator): a valid form passes, and each
    /// rule refuses its own bad value with its catalog message.
    /// </summary>
    public class JobFormValidatorsTests
    {
        private readonly JobFormDTOValidator _validator = new();

        /// <summary>Validates a form changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to a valid form.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private List<string> ErrorsOf(Action<JobFormDTO> change)
        {
            var form = new JobFormDTO { JobId = 5, Questions = FormTestData.ValidQuestions() };
            change(form);
            return [.. _validator.Validate(form).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void Validate_ValidForm_IsValid()
        {
            Assert.Empty(ErrorsOf(_ => { }));
        }

        [Fact]
        public void Validate_NoQuestions_IsValid()
        {
            Assert.Empty(ErrorsOf(form => form.Questions = []));
        }

        [Theory]
        [InlineData((int)QuestionKind.Number)]
        [InlineData((int)QuestionKind.Date)]
        [InlineData((int)QuestionKind.File)]
        [InlineData((int)QuestionKind.Link)]
        [InlineData((int)QuestionKind.LongText)]
        public void Validate_EveryKindWithoutOptions_IsValid(int kind)
        {
            Assert.Empty(ErrorsOf(form => form.Questions.Add(new FormQuestionDTO { Kind = kind, Text = "Tell us more" })));
        }

        [Fact]
        public void Validate_JobIdZero_FailsWithTheJobIdMessage()
        {
            Assert.Equal([JobPortalMessages.JobIdRequired], ErrorsOf(form => form.JobId = 0));
        }

        [Fact]
        public void Validate_TwentyOneQuestions_FailsWithTheTooManyMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionsTooMany], ErrorsOf(form => form.Questions = [.. Enumerable.Range(1, FormLimits.QuestionsMax + 1).Select(number => new FormQuestionDTO { Kind = (int)QuestionKind.ShortText, Text = $"Question {number}" })]));
        }

        [Fact]
        public void Validate_TwentyQuestions_IsValid()
        {
            Assert.Empty(ErrorsOf(form => form.Questions = [.. Enumerable.Range(1, FormLimits.QuestionsMax).Select(number => new FormQuestionDTO { Kind = (int)QuestionKind.ShortText, Text = $"Question {number}" })]));
        }

        [Fact]
        public void Validate_QuestionListNull_FailsWithTheTooManyMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionsTooMany], ErrorsOf(form => form.Questions = null!));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        public void Validate_KindOutOfRange_FailsWithTheKindMessage(int kind)
        {
            Assert.Equal([JobPortalMessages.QuestionKindInvalid], ErrorsOf(form => form.Questions[0].Kind = kind));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public void Validate_QuestionTextMissing_FailsWithTheTextMessage(string? text)
        {
            Assert.Equal([JobPortalMessages.QuestionTextRequired], ErrorsOf(form => form.Questions[0].Text = text));
        }

        [Fact]
        public void Validate_QuestionTextTooLong_FailsWithTheTextMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionTextRequired], ErrorsOf(form => form.Questions[0].Text = new string('a', FormLimits.QuestionTextMaxLength + 1)));
        }

        [Fact]
        public void Validate_QuestionTextOfTwoHundredNinetyEightLettersAndSpaces_IsValid()
        {
            Assert.Empty(ErrorsOf(form => form.Questions[0].Text = " " + new string('a', FormLimits.QuestionTextMaxLength - 2) + " "));
        }

        [Fact]
        public void Validate_QuestionTextLongOnlyWithWhitespace_FailsWithTheTextMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionTextRequired], ErrorsOf(form => form.Questions[0].Text = new string('a', FormLimits.QuestionTextMaxLength) + new string(' ', 100_000)));
        }

        [Fact]
        public void Validate_QuestionTextOfTabsAndLineBreaksOnly_FailsWithTheTextMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionTextRequired], ErrorsOf(form => form.Questions[0].Text = "\t\r\n "));
        }

        [Fact]
        public void Validate_NullQuestion_FailsWithTheQuestionRequiredMessage()
        {
            Assert.Equal([JobPortalMessages.QuestionRequired], ErrorsOf(form => form.Questions.Add(null!)));
        }

        [Fact]
        public void Validate_HelpTextLongOnlyWithWhitespace_FailsWithTheHelpTextMessage()
        {
            Assert.Equal([JobPortalMessages.HelpTextTooLong], ErrorsOf(form => form.Questions[0].HelpText = "Help" + new string(' ', FormLimits.HelpTextMaxLength)));
        }

        [Fact]
        public void Validate_HelpTextTooLong_FailsWithTheHelpTextMessage()
        {
            Assert.Equal([JobPortalMessages.HelpTextTooLong], ErrorsOf(form => form.Questions[0].HelpText = new string('a', FormLimits.HelpTextMaxLength + 1)));
        }

        [Fact]
        public void Validate_OptionsOnAShortText_FailsWithTheOptionsNotAllowedMessage()
        {
            Assert.Equal([JobPortalMessages.OptionsNotAllowed], ErrorsOf(form => form.Questions[0].Options = FormTestData.Options(2)));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(3)]
        public void Validate_YesNoWithoutTwoOptions_FailsWithTheYesNoMessage(int count)
        {
            Assert.Equal([JobPortalMessages.YesNoOptionsInvalid], ErrorsOf(form => form.Questions[1].Options = FormTestData.Options(count)));
        }

        [Fact]
        public void Validate_YesNoBothScreenOut_FailsWithTheScreenOutMessage()
        {
            Assert.Equal([JobPortalMessages.ScreenOutAllOptions], ErrorsOf(form => form.Questions[1].Options.ForEach(option => option.IsScreenOut = true)));
        }

        [Theory]
        [InlineData((int)QuestionKind.SingleChoice, 1)]
        [InlineData((int)QuestionKind.MultipleChoice, 21)]
        public void Validate_ChoiceOptionCountOutOfRange_FailsWithTheChoiceMessage(int kind, int count)
        {
            Assert.Equal([JobPortalMessages.ChoiceOptionsInvalid], ErrorsOf(form =>
            {
                form.Questions[2].Kind = kind;
                form.Questions[2].Options = FormTestData.Options(count);
            }));
        }

        [Fact]
        public void Validate_ChoiceWithTwentyOptions_IsValid()
        {
            Assert.Empty(ErrorsOf(form => form.Questions[2].Options = FormTestData.Options(FormLimits.OptionsMax)));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public void Validate_ChoiceOptionTextMissing_FailsWithTheOptionTextMessage(string? text)
        {
            Assert.Equal([JobPortalMessages.OptionTextRequired], ErrorsOf(form => form.Questions[2].Options[0].Text = text));
        }

        [Fact]
        public void Validate_ChoiceOptionTextTooLong_FailsWithTheOptionTextMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextRequired], ErrorsOf(form => form.Questions[2].Options[0].Text = new string('a', FormLimits.OptionTextMaxLength + 1)));
        }

        [Fact]
        public void Validate_ChoiceOptionTextLongOnlyWithWhitespace_FailsWithTheOptionTextMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextRequired], ErrorsOf(form => form.Questions[2].Options[0].Text = "Organ" + new string('\t', FormLimits.OptionTextMaxLength)));
        }

        [Fact]
        public void Validate_ChoiceOptionTextOfTabsOnly_FailsWithTheOptionTextMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextRequired], ErrorsOf(form => form.Questions[2].Options[0].Text = "\t\t"));
        }

        [Fact]
        public void Validate_YesNoOptionTextTooLong_FailsWithTheOptionTooLongMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextTooLong], ErrorsOf(form => form.Questions[1].Options[0].Text = new string('a', FormLimits.OptionTextMaxLength + 1)));
        }

        [Fact]
        public void Validate_YesNoOptionTextsMissing_IsValid()
        {
            Assert.Empty(ErrorsOf(form => form.Questions[1].Options.ForEach(option => option.Text = null)));
        }

        [Fact]
        public void Validate_ChoiceOptionTextsSameAfterTrimmingATab_FailsWithTheUniqueMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextsNotUnique], ErrorsOf(form => form.Questions[2].Options[1].Text = "\tORGAN\n"));
        }

        [Fact]
        public void Validate_ChoiceOptionTextsSameIgnoringCase_FailsWithTheUniqueMessage()
        {
            Assert.Equal([JobPortalMessages.OptionTextsNotUnique], ErrorsOf(form => form.Questions[2].Options[1].Text = " organ "));
        }

        [Fact]
        public void Validate_ChoiceEveryOptionScreensOut_FailsWithTheScreenOutMessage()
        {
            Assert.Equal([JobPortalMessages.ScreenOutAllOptions], ErrorsOf(form => form.Questions[2].Options.ForEach(option => option.IsScreenOut = true)));
        }

        [Fact]
        public void Validate_QuestionIdZero_FailsWithTheIdsMessage()
        {
            Assert.Equal([JobPortalMessages.FormIdsInvalid], ErrorsOf(form => form.Questions[0].Id = 0));
        }

        [Fact]
        public void Validate_OptionIdNegative_FailsWithTheIdsMessage()
        {
            Assert.Equal([JobPortalMessages.FormIdsInvalid], ErrorsOf(form => form.Questions[2].Options[0].Id = -1));
        }

        [Fact]
        public void Validate_QuestionIdTwice_FailsWithTheIdsMessage()
        {
            Assert.Equal([JobPortalMessages.FormIdsInvalid], ErrorsOf(form =>
            {
                form.Questions[0].Id = 7;
                form.Questions[1].Id = 7;
            }));
        }

        [Fact]
        public void Validate_OptionIdTwiceAcrossQuestions_FailsWithTheIdsMessage()
        {
            Assert.Equal([JobPortalMessages.FormIdsInvalid], ErrorsOf(form =>
            {
                form.Questions[1].Options[0].Id = 9;
                form.Questions[2].Options[0].Id = 9;
            }));
        }

        [Fact]
        public void Validate_KnownIds_IsValid()
        {
            Assert.Empty(ErrorsOf(form =>
            {
                form.Questions[0].Id = 1;
                form.Questions[1].Id = 2;
                form.Questions[1].Options[0].Id = 3;
                form.Questions[1].Options[1].Id = 4;
            }));
        }
    }
}
