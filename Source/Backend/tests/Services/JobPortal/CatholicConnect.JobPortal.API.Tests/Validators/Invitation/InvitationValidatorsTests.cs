namespace CatholicConnect.JobPortal.API.Tests.Validators.Invitation
{
    /// <summary>
    /// Tests for the Invitation validators (PHASE.md D7-17): the page size of My Invitations and Blocked Employers up to 50, the decline id and the employer of
    /// an unblock (kind 1 to 3, id above 0).
    /// </summary>
    public class InvitationValidatorsTests
    {
        [Fact]
        public void MyInvitationQuery_PageSizeUpTo50()
        {
            var validator = new MyInvitationQueryDTOValidator();

            Assert.True(validator.Validate(new MyInvitationQueryDTO { PageSize = 50 }).IsValid);
            Assert.Equal([JobPortalMessages.SeekerPageSizeInvalid], validator.Validate(new MyInvitationQueryDTO { PageSize = 51 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.PageNumberInvalid], validator.Validate(new MyInvitationQueryDTO { PageNumber = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.True(new MyInvitationQueryDTO().PendingOnly);
        }

        [Fact]
        public void BlockedEmployerQuery_PageSizeUpTo50()
        {
            var validator = new BlockedEmployerQueryDTOValidator();

            Assert.True(validator.Validate(new BlockedEmployerQueryDTO { PageSize = 50 }).IsValid);
            Assert.Equal([JobPortalMessages.SeekerPageSizeInvalid], validator.Validate(new BlockedEmployerQueryDTO { PageSize = 51 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Decline_NeedsAnInvitationId()
        {
            var validator = new InvitationDeclineDTOValidator();

            Assert.True(validator.Validate(new InvitationDeclineDTO { Id = 4, BlockEmployer = true }).IsValid);
            Assert.Equal([JobPortalMessages.InvitationIdRequired], validator.Validate(new InvitationDeclineDTO()).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, 5, true)]
        [InlineData(3, 99, true)]
        [InlineData(0, 5, false)]
        [InlineData(4, 5, false)]
        [InlineData(2, 0, false)]
        public void EmployerBlock_KindOneToThreeAndAnId(int kind, int id, bool valid)
        {
            var result = new EmployerBlockDTOValidator().Validate(new EmployerBlockDTO { EmployerKind = kind, EmployerId = id });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(JobPortalMessages.InvitationEmployerInvalid, error.ErrorMessage));
        }
    }
}
