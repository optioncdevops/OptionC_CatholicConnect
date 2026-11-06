namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ResultArgs{T}"/>: the typed response envelope.
    /// </summary>
    public class ResultArgsOfTTests
    {
        [Fact]
        public void New_NoValues_DefaultsToSuccess()
        {
            var result = new ResultArgs<string>();

            Assert.Equal(200L, result.StatusCode);
            Assert.Equal("Success", result.StatusMessage);
        }

        [Fact]
        public void New_NoValues_HasEmptyTraceIdAndNoData()
        {
            var result = new ResultArgs<string>();

            Assert.Equal(string.Empty, result.TraceId);
            Assert.Null(result.ResultData);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void ResultData_TypedPayload_KeepsItsType()
        {
            var result = new ResultArgs<List<int>> { ResultData = [1, 2, 3] };

            Assert.NotNull(result.ResultData);
            Assert.Equal(3, result.ResultData.Count);
        }

        [Fact]
        public void New_ValueTypePayload_DefaultsToZero()
        {
            var result = new ResultArgs<int>();

            Assert.Equal(0, result.ResultData);
        }

        [Fact]
        public void Type_TypedEnvelope_HasNoTimestampOrRowUniqueId()
        {
            Assert.Null(typeof(ResultArgs<int>).GetProperty("Timestamp"));
            Assert.Null(typeof(ResultArgs<int>).GetProperty("RowUniqueId"));
        }
    }
}
