namespace CatholicConnect.Congregation.API.Tests.Validators.Assignment
{
    /// <summary>
    /// Tests for <see cref="AssignmentQueryDTOValidator"/> (Assignment/GetAssignments): the kinds 1, 2, 4, 5 and 6 pass, the retired kind 3 (Parish Institution, phase IN1)
    /// and a kind out of range are refused, and the status and approval filters keep their ranges.
    /// </summary>
    public class AssignmentQueryDTOValidatorTests
    {
        private readonly AssignmentQueryDTOValidator _validator = new();

        /// <summary>Every live kind passes.</summary>
        /// <param name="kind">The kind filter.</param>
        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void Validate_LiveKind_Passes(byte kind)
        {
            Assert.True(_validator.Validate(new AssignmentQueryDTO { AssignmentKind = kind }).IsValid);
        }

        /// <summary>The retired kind 3 and a kind out of range are refused with the kind message.</summary>
        /// <param name="kind">The kind filter.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(7)]
        public void Validate_RetiredOrUnknownKind_FailsWithKindInvalid(byte kind)
        {
            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Assert.Single(_validator.Validate(new AssignmentQueryDTO { AssignmentKind = kind }).Errors).ErrorMessage);
        }

        /// <summary>The status and approval filters outside their ranges are refused.</summary>
        [Fact]
        public void Validate_StatusAndApprovalOutOfRange_Fail()
        {
            Assert.Equal(DPCommonMessages.StatusFilterInvalid, Assert.Single(_validator.Validate(new AssignmentQueryDTO { Status = 5 }).Errors).ErrorMessage);
            Assert.Equal(CongregationMessages.ApprovalStatusInvalid, Assert.Single(_validator.Validate(new AssignmentQueryDTO { ApprovalStatus = 4 }).Errors).ErrorMessage);
        }
    }
}
