namespace CatholicConnect.Donor.API.Tests.Validators.Membership
{
    /// <summary>
    /// Tests for the organisation view validators (<see cref="MembershipQueryDTOValidator"/>, <see cref="MembershipRespondDTOValidator"/>): a
    /// valid input passes and each failing rule gives its catalog message.
    /// </summary>
    public class MembershipValidatorTests
    {
        [Theory]
        [InlineData("Referred", true)]
        [InlineData("invited", true)]
        [InlineData("Other", false)]
        public void MembershipQuery_Status_MustBeReferredOrInvited(string status, bool valid)
        {
            var result = new MembershipQueryDTOValidator().Validate(new MembershipQueryDTO { Status = status });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal(DonorMessages.MembershipStatusInvalid, Assert.Single(result.Errors).ErrorMessage);
            }
        }

        [Fact]
        public void MembershipRespond_NoInvitation_FailsWithInvitationRequired()
        {
            Assert.Equal(DonorMessages.InvitationRequired, Assert.Single(new MembershipRespondDTOValidator().Validate(new MembershipRespondDTO()).Errors).ErrorMessage);
            Assert.True(new MembershipRespondDTOValidator().Validate(new MembershipRespondDTO { MembershipId = 4 }).IsValid);
        }
    }
}
