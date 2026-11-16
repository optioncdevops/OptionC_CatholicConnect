namespace CatholicConnect.Diocese.Application.Tests.Services.Ministry
{
    /// <summary>
    /// Tests of the phase 6 delete guard of a ministry as the status map describes it: a body that still has live activities or minutes answers Conflict with its own message, on a delete
    /// and (defensively) on a refusal of an add or update, and the code -11 is the one the procedure returns (-4 is already a member code of that procedure).
    /// </summary>
    public class MinistryDeleteGuardTests
    {
        [Fact]
        public void StatusCode_IsMinusEleven()
        {
            Assert.Equal(-11, (int)MinistrySaveStatus.HasActivityOrMinutes);
        }

        [Fact]
        public void DescribeDelete_HasActivityOrMinutes_IsConflictWithItsMessage()
        {
            var (code, message) = MinistryStatusMap.DescribeDelete(new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.HasActivityOrMinutes });

            Assert.Equal(ErrorCodes.Conflict, code);
            Assert.Equal("This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted.", message);
        }

        [Theory]
        [InlineData(MinistryKind.Association)]
        [InlineData(MinistryKind.Council)]
        [InlineData(MinistryKind.Commission)]
        [InlineData(MinistryKind.Community)]
        public void Refusal_HasActivityOrMinutes_IsConflictForEveryKind(MinistryKind kind)
        {
            var (code, message) = MinistryStatusMap.Refusal(kind, new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.HasActivityOrMinutes });

            Assert.Equal(ErrorCodes.Conflict, code);
            Assert.Equal(DioceseMessages.MinistryHasActivityOrMinutes, message);
        }

        [Fact]
        public void DescribeDelete_DoneAndNotFound_AreUnchanged()
        {
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), MinistryStatusMap.DescribeDelete(new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.Done }));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), MinistryStatusMap.DescribeDelete(new MinistryOutcomeResult { Result = (int)MinistrySaveStatus.NotFound }));
        }
    }
}
