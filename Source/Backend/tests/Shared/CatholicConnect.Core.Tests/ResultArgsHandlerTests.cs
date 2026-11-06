namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="ResultArgsHandler"/>: an explicit status is kept, a status of 0 is resolved from the verb and the data.
    /// </summary>
    public sealed class ResultArgsHandlerTests
    {
        [Fact]
        public void SetResultArgs_NullResult_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ResultArgsHandler.SetResultArgs(null!, APIHttpType.HttpGet));
        }

        [Fact]
        public void SetResultArgs_NullTypedResult_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ResultArgsHandler.SetResultArgs((ResultArgs<string>)null!, APIHttpType.HttpGet));
        }

        [Theory]
        [InlineData(APIHttpType.HttpGet)]
        [InlineData(APIHttpType.HttpPost)]
        [InlineData(APIHttpType.HttpDelete)]
        [InlineData(APIHttpType.HttpPut)]
        [InlineData(APIHttpType.HttpQuery)]
        public void SetResultArgs_StatusAlreadySet_KeepsStatusAndMessage(APIHttpType type)
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = "Duplicate name." };

            ResultArgsHandler.SetResultArgs(result, type);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("Duplicate name.", result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_StatusAlreadySetWithoutMessage_FillsSaveFailedMessage()
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = null };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpGet);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_TypedStatusAlreadySetWithoutMessage_FillsUndefinedMessage()
        {
            var result = new ResultArgs<string> { StatusCode = ErrorCodes.NotFound, StatusMessage = null };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpGet);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.Undefined, result.StatusMessage);
        }

        [Theory]
        [InlineData(APIHttpType.HttpPost, 5, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(APIHttpType.HttpPost, "7", ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(APIHttpType.HttpPost, 0, ErrorCodes.Failed, ErrorMessages.SaveFailed)]
        [InlineData(APIHttpType.HttpPost, -3, ErrorCodes.Failed, ErrorMessages.SaveFailed)]
        [InlineData(APIHttpType.HttpPost, "not a number", ErrorCodes.Failed, ErrorMessages.SaveFailed)]
        [InlineData(APIHttpType.HttpPost, null, ErrorCodes.Failed, ErrorMessages.SaveFailed)]
        [InlineData(APIHttpType.HttpGet, "a row", ErrorCodes.Success, ErrorMessages.Success)]
        [InlineData(APIHttpType.HttpGet, null, ErrorCodes.NoRecordFound, ErrorMessages.NoRecordFound)]
        [InlineData(APIHttpType.HttpDelete, 1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(APIHttpType.HttpDelete, 0, ErrorCodes.Failed, ErrorMessages.DeleteFailed)]
        [InlineData(APIHttpType.HttpDelete, null, ErrorCodes.Failed, ErrorMessages.DeleteFailed)]
        [InlineData(APIHttpType.HttpPut, "saved", ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(APIHttpType.HttpPut, null, ErrorCodes.Failed, ErrorMessages.SaveFailed)]
        [InlineData(APIHttpType.HttpQuery, "rows", ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully)]
        [InlineData(APIHttpType.HttpQuery, null, ErrorCodes.NoRecordFound, ErrorMessages.NoRecordFound)]
        public void SetResultArgs_StatusZero_ResolvesStatusAndMessageFromVerbAndData(APIHttpType type, object? data, int expectedStatus, string expectedMessage)
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = data };

            ResultArgsHandler.SetResultArgs(result, type);

            Assert.Equal(expectedStatus, result.StatusCode);
            Assert.Equal(expectedMessage, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_StatusZeroWithMessage_KeepsTheGivenMessageOnSuccess()
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = "Province saved.", ResultData = 9 };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpPost);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Province saved.", result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_StatusZeroWithMessageAndNoData_KeepsTheGivenMessageOnNoRecord()
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = "Nothing here.", ResultData = null };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpGet);

            Assert.Equal(ErrorCodes.NoRecordFound, result.StatusCode);
            Assert.Equal("Nothing here.", result.StatusMessage);
        }

        [Theory]
        [InlineData("Province saved.")]
        [InlineData(null)]
        public void SetResultArgs_UnknownVerb_ReturnsFailedWithUnknownError(string? message)
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = message, ResultData = 1 };

            ResultArgsHandler.SetResultArgs(result, (APIHttpType)99);

            Assert.Equal(ErrorCodes.Failed, result.StatusCode);
            Assert.Equal(ErrorMessages.UnknownError, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_TypedPostWithPositiveCount_ReturnsCreated()
        {
            var result = new ResultArgs<int> { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = 5 };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpPost);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_TypedDeleteWithZeroCount_ReturnsFailedDeleteFailed()
        {
            var result = new ResultArgs<int> { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = 0 };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpDelete);

            Assert.Equal(ErrorCodes.Failed, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_TypedGetWithoutData_ReturnsNoRecordFound()
        {
            var result = new ResultArgs<string> { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = null };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpGet);

            Assert.Equal(ErrorCodes.NoRecordFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_TypedPutWithData_ReturnsSuccess()
        {
            var result = new ResultArgs<string> { StatusCode = ErrorCodes.NoRowsAffected, StatusMessage = null, ResultData = "updated" };

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpPut);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public void SetResultArgs_DefaultResult_IsLeftAsSuccessBecauseTheDefaultStatusIsNotZero()
        {
            var result = new ResultArgs();

            ResultArgsHandler.SetResultArgs(result, APIHttpType.HttpPost);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
        }
    }
}
