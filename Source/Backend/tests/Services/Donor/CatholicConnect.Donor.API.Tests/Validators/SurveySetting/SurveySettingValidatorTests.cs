namespace CatholicConnect.Donor.API.Tests.Validators.SurveySetting
{
    /// <summary>
    /// Tests of SurveySettingDTOValidator: exactly one kind enabled (legacy "enable any one.", browser only).
    /// </summary>
    public class SurveySettingValidatorTests
    {
        /// <summary>One enabled is valid; none or both is refused with the server text.</summary>
        /// <param name="isDefault">The default switch.</param>
        /// <param name="isEvent">The event switch.</param>
        /// <param name="valid">Whether it is valid.</param>
        [Theory]
        [InlineData(true, false, true)]
        [InlineData(false, true, true)]
        [InlineData(true, true, false)]
        [InlineData(false, false, false)]
        public void Save_ExactlyOne_IsChecked(bool isDefault, bool isEvent, bool valid)
        {
            var result = new SurveySettingDTOValidator().Validate(new SurveySettingDTO { IsDefaultEnabled = isDefault, IsEventEnabled = isEvent });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.SurveySettingExactlyOne, Assert.Single(result.Errors).ErrorMessage);
            }
        }
    }
}
