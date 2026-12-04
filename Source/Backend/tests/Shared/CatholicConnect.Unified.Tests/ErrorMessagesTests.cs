namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ErrorMessages"/>: the user-facing texts returned with a status code.
    /// </summary>
    public class ErrorMessagesTests
    {
        [Theory]
        [InlineData(ErrorMessages.Success, "Success")]
        [InlineData(ErrorMessages.SavedSuccessfully, "Saved successfully.")]
        [InlineData(ErrorMessages.UpdatedSuccessfully, "Updated successfully.")]
        [InlineData(ErrorMessages.DeleteSuccess, "Deleted successfully.")]
        [InlineData(ErrorMessages.InternalServerError, "An internal server error occurred.")]
        [InlineData(ErrorMessages.BadRequest, "Invalid request.")]
        [InlineData(ErrorMessages.NotFound, "Resource not found.")]
        [InlineData(ErrorMessages.NoRecordFound, "No record found.")]
        [InlineData(ErrorMessages.UnAuthorized, "Unauthorized access.")]
        [InlineData(ErrorMessages.DataRetrievedSuccessfully, "Data retrieved successfully.")]
        [InlineData(ErrorMessages.Exist, "Record already exists.")]
        [InlineData(ErrorMessages.SaveFailed, "Failed to save record.")]
        [InlineData(ErrorMessages.DeleteFailed, "Failed to delete record.")]
        [InlineData(ErrorMessages.UnknownError, "An unknown error occurred.")]
        [InlineData(ErrorMessages.Forbidden, "You do not have permission to perform this action.")]
        public void Message_Constant_HasTheDocumentedText(string actual, string expected)
        {
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Messages_AllConstants_AreFilledAndDistinct()
        {
            string[] values = [.. typeof(ErrorMessages)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => (string)field.GetRawConstantValue()!)];

            Assert.All(values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
            Assert.Equal(values.Length, values.Distinct().Count());
        }

        [Fact]
        public void HttpTokenLoginFailed_Template_HasTheStatusCodePlaceholder()
        {
            Assert.Contains("{0}", ErrorMessages.HttpTokenLoginFailed, StringComparison.Ordinal);
        }
    }
}
