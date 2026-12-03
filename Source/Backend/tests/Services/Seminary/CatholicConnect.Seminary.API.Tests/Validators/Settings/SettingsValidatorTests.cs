namespace CatholicConnect.Seminary.API.Tests.Validators.Settings
{
    /// <summary>
    /// Tests for the Settings validators: each failing rule (stage, move step, grade, credit category, applies-to, setting values) answers its message and a valid value passes.
    /// </summary>
    public class SettingsValidatorTests
    {
        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void YearLevel_StageOutOfRange_IsRefused()
        {
            Assert.Contains(SeminaryMessages.StageInvalid, Messages(new YearLevelDTOValidator(), new YearLevelDTO { Name = "Theology I", StageId = 6 }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void YearLevelMove_StepNotOne_IsRefused(int step)
        {
            Assert.Contains(SeminaryMessages.StepInvalid, Messages(new YearLevelMoveDTOValidator(), new YearLevelMoveDTO { Id = 1, Step = step }));
        }

        [Fact]
        public void Grade_Empty_IsRefused()
        {
            Assert.Contains(SeminaryMessages.GradeRequired, Messages(new GradeScaleDTOValidator(), new GradeScaleDTO()));
        }

        [Fact]
        public void MasterValue_CreditCategoryOutsideCourseAreas_IsRefused()
        {
            Assert.Contains(SeminaryMessages.CreditCategoryInvalid, Messages(new MasterValueDTOValidator(), new MasterValueDTO { MasterType = 2, Value = "Parish", CreditCategory = 1 }));
        }

        [Fact]
        public void MasterValue_CourseAreaWithCategory_Passes()
        {
            Assert.True(new MasterValueDTOValidator().Validate(new MasterValueDTO { MasterType = 1, Value = "Philosophy", CreditCategory = 1 }).IsValid);
        }

        [Fact]
        public void MasterValue_AppliesToOutOfRange_IsRefused()
        {
            Assert.Contains(SeminaryMessages.AppliesToInvalid, Messages(new MasterValueDTOValidator(), new MasterValueDTO { MasterType = 3, Value = "Health", AppliesTo = [1, 9] }));
        }

        [Fact]
        public void SettingValues_OutOfRange_AreRefused()
        {
            var messages = Messages(new SettingValuesDTOValidator(), new SettingValuesDTO { PhilosophyCreditMinimum = -1, TheologyCreditMinimum = 12, RetentionYears = 0 }).ToList();

            Assert.Contains(SeminaryMessages.CreditMinimumInvalid, messages);
            Assert.Contains(SeminaryMessages.RetentionInvalid, messages);
        }
    }
}
