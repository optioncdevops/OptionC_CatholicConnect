namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ResultArgs"/>: the default values of the response envelope.
    /// </summary>
    public class ResultArgsTests
    {
        [Fact]
        public void New_NoValues_DefaultsToSuccess()
        {
            var result = new ResultArgs();

            Assert.Equal(200L, result.StatusCode);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Success", result.StatusMessage);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
        }

        [Fact]
        public void New_NoValues_HasNoDataErrorsOrRowId()
        {
            var result = new ResultArgs();

            Assert.Null(result.ResultData);
            Assert.Empty(result.Errors);
            Assert.Null(result.RowUniqueId);
        }

        [Fact]
        public void New_NoValues_HasAGuidTraceId()
        {
            var result = new ResultArgs();

            Assert.True(Guid.TryParse(result.TraceId, out _));
        }

        [Fact]
        public void New_TwoInstances_HaveDifferentTraceIds()
        {
            Assert.NotEqual(new ResultArgs().TraceId, new ResultArgs().TraceId);
        }

        [Fact]
        public void New_NoValues_TimestampIsNowInUtc()
        {
            var before = DateTime.UtcNow;

            var result = new ResultArgs();

            Assert.Equal(DateTimeKind.Utc, result.Timestamp.Kind);
            Assert.InRange(result.Timestamp, before, DateTime.UtcNow);
        }

        [Fact]
        public void Errors_AddedEntries_AreKept()
        {
            var result = new ResultArgs();

            result.Errors.Add(new ErrorDetail("Name", "Name is required."));

            var detail = Assert.Single(result.Errors);
            Assert.Equal("Name", detail.Field);
            Assert.Equal("Name is required.", detail.Message);
        }

        [Fact]
        public void Errors_TwoInstances_DoNotShareTheList()
        {
            var first = new ResultArgs();
            var second = new ResultArgs();

            first.Errors.Add(new ErrorDetail("A", "b"));

            Assert.Empty(second.Errors);
        }

        [Fact]
        public void ResultData_AnyObject_IsKept()
        {
            var result = new ResultArgs { ResultData = 42 };

            Assert.Equal(42, result.ResultData);
        }
    }
}
