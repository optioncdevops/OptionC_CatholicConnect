namespace CatholicConnect.Parish.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="ConsumeLoginTransferDTOValidator"/>: the transfer id must not be empty; whether it is a real transfer is decided in the database.
    /// </summary>
    public class ConsumeLoginTransferValidatorTests
    {
        [Fact]
        public void Validate_RealLookingId_IsValid()
        {
            Assert.True(new ConsumeLoginTransferDTOValidator().Validate(new ConsumeLoginTransferDTO { TransferId = Guid.NewGuid() }).IsValid);
        }

        [Fact]
        public void Validate_EmptyId_FailsWithTransferIdRequired()
        {
            var result = new ConsumeLoginTransferDTOValidator().Validate(new ConsumeLoginTransferDTO());

            Assert.Single(result.Errors);
            Assert.Equal(ParishMessages.TransferIdRequired, result.Errors[0].ErrorMessage);
        }
    }
}
