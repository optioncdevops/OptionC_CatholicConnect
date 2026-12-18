namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyRegisterUsersDTOValidator"/>: an event id above zero, a user list of at most 1000 characters made of positive ids.
    /// </summary>
    public class LegacyRegisterUsersDTOValidatorTests
    {
        private static string[] Messages(int eventId, string? usersList)
        {
            return [.. new LegacyRegisterUsersDTOValidator().Validate(new LegacyRegisterUsersDTO { EventId = eventId, UsersList = usersList }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(15, "12,34,56"));
        }

        [Fact]
        public void NoEventAndNoUsers_AreRequired()
        {
            Assert.Equal([LegacyDioceseMessages.TrainingEventRequired, LegacyDioceseMessages.TrainingUsersRequired], Messages(0, " "));
        }

        [Fact]
        public void ListTooLong_IsRefused()
        {
            string list = string.Join(',', Enumerable.Repeat("1234567", 130));

            Assert.Equal([LegacyDioceseMessages.TrainingUsersTooMany], Messages(15, list));
        }

        [Theory]
        [InlineData("12,,34")]
        [InlineData("12,abc")]
        [InlineData("0")]
        [InlineData("12;34")]
        public void InvalidIds_AreRefused(string list)
        {
            Assert.Equal([LegacyDioceseMessages.TrainingUsersInvalid], Messages(15, list));
        }
    }
}
