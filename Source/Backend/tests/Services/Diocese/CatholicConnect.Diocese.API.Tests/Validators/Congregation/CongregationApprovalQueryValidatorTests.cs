namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationApprovalQueryDTOValidator"/> and <see cref="CongregationPortalManagedQueryDTOValidator"/> (phase RC8): the filters of the Approvals
    /// list and the presence of the read-only switch.
    /// </summary>
    public class CongregationApprovalQueryValidatorTests
    {
        private readonly CongregationApprovalQueryDTOValidator _validator = new();

        /// <summary>A query without filters, and one with every valid filter, pass.</summary>
        [Fact]
        public void ValidQueries_Pass()
        {
            Assert.True(_validator.Validate(new CongregationApprovalQueryDTO()).IsValid);
            Assert.True(_validator.Validate(new CongregationApprovalQueryDTO { PresenceId = 3, ItemKind = 2, ApprovalStatus = 3, AssignmentKind = 5, Search = "Zz", SortBy = "status" }).IsValid);
            Assert.True(_validator.Validate(new CongregationApprovalQueryDTO { AssignmentKind = (byte)CongregationAssignmentKind.Institution }).IsValid);
        }

        /// <summary>Each invalid filter fails with its catalog message.</summary>
        /// <param name="presenceId">The presence.</param>
        /// <param name="itemKind">The item kind.</param>
        /// <param name="status">The status.</param>
        /// <param name="assignmentKind">The assignment kind.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(0, null, null, null, DPCommonMessages.CongregationRequired)]
        [InlineData(null, 3, null, null, DPCommonMessages.ApprovalItemKindInvalid)]
        [InlineData(null, null, 4, null, DPCommonMessages.ApprovalStatusInvalid)]
        [InlineData(null, null, 0, null, DPCommonMessages.ApprovalStatusInvalid)]
        [InlineData(null, null, null, 1, DPCommonMessages.ApprovalAssignmentKindInvalid)]
        [InlineData(null, null, null, 6, DPCommonMessages.ApprovalAssignmentKindInvalid)]
        [InlineData(null, null, null, 3, DPCommonMessages.ApprovalAssignmentKindInvalid)]
        public void InvalidFilters_Fail(int? presenceId, int? itemKind, int? status, int? assignmentKind, string message)
        {
            var query = new CongregationApprovalQueryDTO
            {
                PresenceId = presenceId,
                ItemKind = (byte?)itemKind,
                ApprovalStatus = (byte?)status,
                AssignmentKind = (byte?)assignmentKind
            };

            var result = _validator.Validate(query);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        /// <summary>The switch needs a presence.</summary>
        [Fact]
        public void PortalManaged_NeedsAPresence()
        {
            var validator = new CongregationPortalManagedQueryDTOValidator();

            Assert.True(validator.Validate(new CongregationPortalManagedQueryDTO { PresenceId = 1 }).IsValid);
            Assert.False(validator.Validate(new CongregationPortalManagedQueryDTO()).IsValid);
        }
    }
}
