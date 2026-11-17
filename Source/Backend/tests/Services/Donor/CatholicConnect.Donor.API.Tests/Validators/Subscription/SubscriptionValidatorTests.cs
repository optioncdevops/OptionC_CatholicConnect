namespace CatholicConnect.Donor.API.Tests.Validators.Subscription
{
    /// <summary>
    /// Tests for the subscription validators (<see cref="OrganizationSubscriptionDTOValidator"/>, <see cref="GroupSubscriptionDTOValidator"/>):
    /// a valid input passes and each failing rule gives its catalog message.
    /// </summary>
    public class SubscriptionValidatorTests
    {
        [Fact]
        public void Subscriptions_NoId_FailWithTheMessages()
        {
            Assert.Equal(DonorMessages.OrganizationRequired, Assert.Single(new OrganizationSubscriptionDTOValidator().Validate(new OrganizationSubscriptionDTO()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.GroupRequired, Assert.Single(new GroupSubscriptionDTOValidator().Validate(new GroupSubscriptionDTO()).Errors).ErrorMessage);
            Assert.True(new GroupSubscriptionDTOValidator().Validate(new GroupSubscriptionDTO { GroupId = 9, IsSubscribed = true }).IsValid);
        }
    }
}
