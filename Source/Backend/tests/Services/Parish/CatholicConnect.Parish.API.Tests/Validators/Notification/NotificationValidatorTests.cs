namespace CatholicConnect.Parish.API.Tests.Validators.Notification
{
    /// <summary>
    /// Tests for <see cref="NotificationQueryDTOValidator"/> and <see cref="NotificationIdDTOValidator"/>: the shared paging rules and a positive identifier.
    /// </summary>
    public class NotificationValidatorTests
    {
        [Fact]
        public void Query_Defaults_IsValid()
        {
            Assert.True(new NotificationQueryDTOValidator().Validate(new NotificationQueryDTO { UnreadOnly = true }).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsInvalid()
        {
            Assert.False(new NotificationQueryDTOValidator().Validate(new NotificationQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void Id_Positive_IsValid()
        {
            Assert.True(new NotificationIdDTOValidator().Validate(new NotificationIdDTO { Id = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Id_NotPositive_GivesTheCatalogMessage(int id)
        {
            var errors = new NotificationIdDTOValidator().Validate(new NotificationIdDTO { Id = id }).Errors;

            Assert.Equal(ParishMessages.NotificationInvalid, Assert.Single(errors).ErrorMessage);
        }
    }
}
