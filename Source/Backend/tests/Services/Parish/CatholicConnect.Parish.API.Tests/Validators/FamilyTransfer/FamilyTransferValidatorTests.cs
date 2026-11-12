namespace CatholicConnect.Parish.API.Tests.Validators.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferDTOValidator"/>: a valid dialog passes and each failing rule gives its catalog message.
    /// </summary>
    public class FamilyTransferValidatorTests
    {
        private static FamilyTransferDTO Transfer()
        {
            return new FamilyTransferDTO { FamilyId = 6, ToParishId = 13, PastorFeedback = "Moved To The New Parish." };
        }

        private static string[] Messages(FamilyTransferDTO input)
        {
            return [.. new FamilyTransferDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Transfer_ValidDialog_IsValid()
        {
            Assert.Empty(Messages(Transfer()));
        }

        [Fact]
        public void Transfer_EmptyDialog_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.FamilyInvalid, ParishMessages.TransferParishRequired, ParishMessages.PastorFeedbackRequired], Messages(new FamilyTransferDTO()));
        }

        [Fact]
        public void Transfer_MissionParishZero_FailsWithSelectionInvalid()
        {
            var input = Transfer();
            input.ToMissionParishId = 0;

            Assert.Equal([ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Transfer_FeedbackTooLong_FailsWithTooLong()
        {
            var input = Transfer();
            input.PastorFeedback = new string('f', FamilyLimits.PastorFeedbackMaxLength + 1);

            Assert.Equal([ParishMessages.PastorFeedbackTooLong], Messages(input));
        }
    }
}
