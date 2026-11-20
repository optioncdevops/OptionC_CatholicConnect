namespace CatholicConnect.Donor.API.Tests.Validators.SurveyShare
{
    /// <summary>
    /// Tests of the survey share validators: a positive survey; at least one donor or group; at most 100 distinct positive donors and 50 distinct
    /// positive groups; the pickers' survey and paging.
    /// </summary>
    public class SurveyShareValidatorTests
    {
        /// <summary>A donor or a group alone is enough; 100 donors and 50 groups are the most.</summary>
        [Fact]
        public void Share_Valid_IsValid()
        {
            Assert.True(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, DonorIds = [7] }).IsValid);
            Assert.True(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, GroupIds = [3] }).IsValid);
            Assert.True(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, DonorIds = [.. Enumerable.Range(1, SurveyLimits.ShareDonorsMax)], GroupIds = [.. Enumerable.Range(1, SurveyLimits.ShareGroupsMax)] }).IsValid);
        }

        /// <summary>Each failing rule answers its message.</summary>
        [Fact]
        public void Share_Invalid_AnswersItsMessage()
        {
            Assert.Equal(DonorMessages.SurveyShareRecipientsRequired, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4 }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { DonorIds = [7] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveyShareDonorsTooMany, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, DonorIds = [.. Enumerable.Range(1, SurveyLimits.ShareDonorsMax + 1)] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveyShareGroupsTooMany, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, GroupIds = [.. Enumerable.Range(1, SurveyLimits.ShareGroupsMax + 1)] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.SurveyShareDonorDuplicate, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, DonorIds = [7, 7] }).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.ShareGroupsDuplicate, Assert.Single(new SurveyShareDTOValidator().Validate(new SurveyShareDTO { SurveyId = 4, GroupIds = [3, 3] }).Errors).ErrorMessage);
        }

        /// <summary>The pickers need a survey and valid paging.</summary>
        [Fact]
        public void Picker_Rules_AreChecked()
        {
            Assert.True(new SurveySharePickerQueryDTOValidator().Validate(new SurveySharePickerQueryDTO { SurveyId = 4 }).IsValid);
            Assert.Equal(DonorMessages.SurveySelectRequired, Assert.Single(new SurveySharePickerQueryDTOValidator().Validate(new SurveySharePickerQueryDTO()).Errors).ErrorMessage);
            Assert.False(new SurveySharePickerQueryDTOValidator().Validate(new SurveySharePickerQueryDTO { SurveyId = 4, PageNumber = 0 }).IsValid);
        }
    }
}
