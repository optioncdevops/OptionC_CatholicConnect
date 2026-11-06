namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ErrorMessages"/>: the user-facing texts returned with a status code.
    /// </summary>
    public class ErrorMessagesTests
    {
        [Theory]
        [InlineData(ErrorMessages.Success, "Success")]
        [InlineData(ErrorMessages.SavedSuccessfully, "Saved Successfully.")]
        [InlineData(ErrorMessages.UpdatedSuccessfully, "Updated Successfully.")]
        [InlineData(ErrorMessages.DeleteSuccess, "Deleted Successfully.")]
        [InlineData(ErrorMessages.InternalServerError, "An Internal Server Error Occurred.")]
        [InlineData(ErrorMessages.BadRequest, "Invalid Request.")]
        [InlineData(ErrorMessages.NotFound, "Resource Not Found.")]
        [InlineData(ErrorMessages.NoRecordFound, "No Record Found.")]
        [InlineData(ErrorMessages.UnAuthorized, "Unauthorized Access.")]
        [InlineData(ErrorMessages.DataRetrievedSuccessfully, "Data Retrieved Successfully.")]
        [InlineData(ErrorMessages.Exist, "Record Already Exists.")]
        [InlineData(ErrorMessages.SaveFailed, "Failed To Save Record.")]
        [InlineData(ErrorMessages.DeleteFailed, "Failed To Delete Record.")]
        [InlineData(ErrorMessages.UnknownError, "An Unknown Error Occurred.")]
        [InlineData(ErrorMessages.Forbidden, "You Do Not Have Permission To Perform This Action.")]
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
