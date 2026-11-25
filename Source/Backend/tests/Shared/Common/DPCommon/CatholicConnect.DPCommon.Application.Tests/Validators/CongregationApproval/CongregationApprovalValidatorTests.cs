namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationApproval
{
    /// <summary>
    /// Tests for the validators of the Approvals inbox (phase RC8): the item, the optional approve note, and the required decline note.
    /// </summary>
    public class CongregationApprovalValidatorTests
    {
        /// <summary>A valid item passes; a wrong kind or row fails with its message.</summary>
        [Fact]
        public void Item_Rules()
        {
            var validator = new CongregationApprovalItemDTOValidator();

            Assert.True(validator.Validate(new CongregationApprovalItemDTO { ItemKind = 2, Id = 1 }).IsValid);
            Assert.Contains(validator.Validate(new CongregationApprovalItemDTO { ItemKind = 3, Id = 1 }).Errors, error => error.ErrorMessage == DPCommonMessages.ApprovalItemKindInvalid);
            Assert.Contains(validator.Validate(new CongregationApprovalItemDTO { ItemKind = 1, Id = 0 }).Errors, error => error.ErrorMessage == DPCommonMessages.SelectionInvalid);
        }

        /// <summary>Approve: the note is optional but limited to its column.</summary>
        [Fact]
        public void Approve_NoteOptionalAndLimited()
        {
            var validator = new CongregationApprovalDecisionDTOValidator();

            Assert.True(validator.Validate(new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 1 }).IsValid);
            Assert.Contains(validator.Validate(new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 1, ApprovalNote = new string('a', CongregationApprovalLimits.ApprovalNoteMaxLength + 1) }).Errors,
                error => error.ErrorMessage == DPCommonMessages.ApprovalNoteTooLong);
        }

        /// <summary>Decline: a missing or blank note fails; a note passes.</summary>
        /// <param name="note">The note.</param>
        /// <param name="valid">Whether it passes.</param>
        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("Another congregation serves there.", true)]
        public void Decline_NoteRequired(string? note, bool valid)
        {
            var result = new CongregationApprovalDeclineDTOValidator().Validate(new CongregationApprovalDeclineDTO { ItemKind = 1, Id = 1, ApprovalNote = note });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Contains(result.Errors, error => error.ErrorMessage == DPCommonMessages.ApprovalNoteRequired);
            }
        }
    }
}
