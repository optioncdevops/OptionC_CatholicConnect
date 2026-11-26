namespace CatholicConnect.Donor.Application.Tests.Constants
{
    /// <summary>
    /// Tests that pin the validation texts and patterns the Donor frontend copies word for word (field audit 2026-11-25): a change here must be
    /// made in the frontend in the same change.
    /// </summary>
    public class DonorMessageCatalogTests
    {
        [Theory]
        [InlineData(DonorMessages.EmailInvalid, "Enter A Valid Email Address.")]
        [InlineData(DonorMessages.FirstNameNoDigits, "First Name Cannot Contain Numbers.")]
        [InlineData(DonorMessages.LastNameNoDigits, "Last Name Cannot Contain Numbers.")]
        [InlineData(DonorMessages.CityNoDigits, "City Cannot Contain Numbers.")]
        [InlineData(DonorMessages.FeedbackEndDateBeforeStart, "End Date Cannot Be Less Than Start Date.")]
        [InlineData(DonorMessages.RecurringRangeInvalid, "Enter A Valid Date Range.")]
        [InlineData(DonorMessages.ReceiptLinesRequired, "Received Quantity Is Required.")]
        [InlineData(DonorMessages.SurveyEventRequired, "Event Is Required.")]
        [InlineData(DonorMessages.PhoneNumberRequired, "Phone Number Is Required.")]
        [InlineData(DonorMessages.PhoneNumberInvalid, "Phone Number Must Be 10 Digits.")]
        public void Message_HasTheTextTheFrontendShows(string actual, string expected)
        {
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void DateRangeMessages_AreTheOneTextOfTheApp()
        {
            Assert.All([DonorMessages.ReportDateRangeInvalid, DonorMessages.DateRangeInvalid, DonorMessages.EndDateBeforeStartDate], text => Assert.Equal(DonorMessages.FeedbackEndDateBeforeStart, text));
        }

        [Fact]
        public void Patterns_AreTheOnesTheFrontendUses()
        {
            Assert.Equal(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", AuthenticationLimits.EmailPattern);
            Assert.Equal("^[^0-9]*$", AuthenticationLimits.NoDigitsPattern);
            Assert.Equal(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%&]).+$", AuthenticationLimits.PasswordPattern);
            Assert.Equal(@"^\d{10}$", ProfileLimits.PhonePattern);
        }
    }
}
