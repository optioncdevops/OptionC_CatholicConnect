namespace CatholicConnect.Event.API.Tests.Validators.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationSettingDTOValidator"/>, <see cref="RegistrationQuestionDTOValidator"/> and <see cref="RegistrationFormDTOValidator"/>: the
    /// registration period and the most registrations, the question fields and input values, the size of the form and the unique field names.
    /// </summary>
    public class RegistrationValidatorTests
    {
        private static string[] SettingMessages(RegistrationSettingDTO input)
        {
            return [.. new RegistrationSettingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] FormMessages(RegistrationFormDTO input)
        {
            return [.. new RegistrationFormDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static RegistrationQuestionDTO Dropdown()
        {
            return new RegistrationQuestionDTO { Label = "Shirt Size", InputType = 3, Options = "S,M,L", IsRequired = true };
        }

        [Fact]
        public void Settings_OpenWithAPeriod_IsValid()
        {
            Assert.Empty(SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = true, StartDate = "2030-01-01", EndDate = "2030-01-01", MaxRegistrations = 99999 }));
        }

        [Fact]
        public void Settings_ClosedWithoutDates_IsValid()
        {
            Assert.Empty(SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = false, StartDate = "bad", EndDate = null }));
        }

        [Fact]
        public void Settings_OpenWithoutDates_FailsWithBothDateMessages()
        {
            Assert.Equal([EventMessages.RegistrationStartDateInvalid, EventMessages.RegistrationEndDateInvalid], SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = true, MaxRegistrations = 10 }));
        }

        [Fact]
        public void Settings_EndBeforeStart_FailsWithEndBeforeStart()
        {
            Assert.Equal([EventMessages.RegistrationEndBeforeStart], SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = true, StartDate = "2030-01-02", EndDate = "2030-01-01", MaxRegistrations = 10 }));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(100000)]
        public void Settings_MaxRegistrationsOutOfRange_FailsWithMaxInvalid(int max)
        {
            Assert.Equal([EventMessages.RegistrationMaxInvalid], SettingMessages(new RegistrationSettingDTO { MaxRegistrations = max }));
        }

        [Fact]
        public void Settings_OpenWithZeroMax_FailsWithMaxRequired()
        {
            Assert.Equal([EventMessages.RegistrationMaxRequired], SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = true, StartDate = "2030-01-01", EndDate = "2030-01-02", MaxRegistrations = 0 }));
        }

        [Fact]
        public void Settings_ClosedWithZeroMax_IsValid()
        {
            Assert.Empty(SettingMessages(new RegistrationSettingDTO { IsRegistrationEnabled = false, MaxRegistrations = 0 }));
        }

        [Fact]
        public void Form_ValidQuestions_IsValid()
        {
            var input = new RegistrationFormDTO { Title = "Sign Up", Description = "Tell us more", Questions = [Dropdown(), new RegistrationQuestionDTO { Id = 3, Label = "Birth Date", InputType = 4, Options = "ignored" }] };

            Assert.Empty(FormMessages(input));
        }

        [Fact]
        public void Form_TitleAndDescriptionTooLong_FailWithTheirMessages()
        {
            var input = new RegistrationFormDTO { Title = new string('t', 101), Description = new string('d', 151) };

            Assert.Equal([EventMessages.FormTitleTooLong, EventMessages.FormDescriptionTooLong], FormMessages(input));
        }

        [Fact]
        public void Form_With31Questions_FailsWithTooMany()
        {
            var input = new RegistrationFormDTO { Questions = [.. Enumerable.Range(1, 31).Select(number => new RegistrationQuestionDTO { Label = $"Q{number}", InputType = 1 })] };

            Assert.Contains(EventMessages.QuestionsTooMany, FormMessages(input));
        }

        [Fact]
        public void Form_SameFieldNameTwiceInAnotherCase_FailsWithDuplicate()
        {
            var input = new RegistrationFormDTO { Questions = [Dropdown(), new RegistrationQuestionDTO { Label = " shirt size ", InputType = 1 }] };

            Assert.Equal([EventMessages.QuestionLabelDuplicate], FormMessages(input));
        }

        [Theory]
        [InlineData(-1, "Q", 1, null, EventMessages.QuestionIdInvalid)]
        [InlineData(0, "", 1, null, EventMessages.QuestionLabelRequired)]
        [InlineData(0, "Q", 8, null, EventMessages.QuestionInputTypeInvalid)]
        [InlineData(0, "Q", 0, null, EventMessages.QuestionInputTypeInvalid)]
        [InlineData(0, "First Name", 1, null, EventMessages.QuestionLabelBuiltIn)]
        [InlineData(0, " email ", 5, null, EventMessages.QuestionLabelBuiltIn)]
        [InlineData(0, "LAST NAME", 1, null, EventMessages.QuestionLabelBuiltIn)]
        [InlineData(0, "Q", 2, null, EventMessages.QuestionOptionsRequired)]
        [InlineData(0, "Q", 2, "Only", EventMessages.QuestionOptionsInvalid)]
        [InlineData(0, "Q", 3, "A,,B", EventMessages.QuestionOptionsInvalid)]
        [InlineData(0, "Q", 2, "Veg, veg", EventMessages.QuestionOptionsDuplicate)]
        [InlineData(0, "Q", 3, "A,B,a", EventMessages.QuestionOptionsDuplicate)]
        public void Question_Invalid_FailsWithItsMessage(int id, string label, int inputType, string? options, string message)
        {
            var input = new RegistrationFormDTO { Questions = [new RegistrationQuestionDTO { Id = id, Label = label, InputType = inputType, Options = options }] };

            Assert.Equal([message], FormMessages(input));
        }

        [Theory]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Question_EmailPhoneOrNumber_IsValidWithoutValues(int inputType)
        {
            var input = new RegistrationFormDTO { Questions = [new RegistrationQuestionDTO { Label = "Contact", InputType = inputType }] };

            Assert.Empty(FormMessages(input));
        }

        [Fact]
        public void Question_LabelOf101Characters_FailsWithTooLong()
        {
            var input = new RegistrationFormDTO { Questions = [new RegistrationQuestionDTO { Label = new string('q', 101), InputType = 1 }] };

            Assert.Equal([EventMessages.QuestionLabelTooLong], FormMessages(input));
        }

        [Fact]
        public void Question_21OptionsOrAnOptionOf51Characters_FailsWithOptionsInvalid()
        {
            var many = new RegistrationFormDTO { Questions = [new RegistrationQuestionDTO { Label = "Q", InputType = 2, Options = string.Join(',', Enumerable.Range(1, 21)) }] };
            var longOne = new RegistrationFormDTO { Questions = [new RegistrationQuestionDTO { Label = "Q", InputType = 2, Options = "A," + new string('b', 51) }] };

            Assert.Equal([EventMessages.QuestionOptionsInvalid], FormMessages(many));
            Assert.Equal([EventMessages.QuestionOptionsInvalid], FormMessages(longOne));
        }
    }
}
