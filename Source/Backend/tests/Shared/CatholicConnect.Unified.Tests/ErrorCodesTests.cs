namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ErrorCodes"/>: the status codes that services place in a result and clients read.
    /// </summary>
    public class ErrorCodesTests
    {
        [Theory]
        [InlineData(ErrorCodes.Success, 200)]
        [InlineData(ErrorCodes.Created, 201)]
        [InlineData(ErrorCodes.Updated, 202)]
        [InlineData(ErrorCodes.Failed, 203)]
        [InlineData(ErrorCodes.NoRecordFound, 204)]
        [InlineData(ErrorCodes.Deleted, 205)]
        [InlineData(ErrorCodes.Exist, 206)]
        [InlineData(ErrorCodes.CustomMessage, 102)]
        [InlineData(ErrorCodes.BadRequest, 400)]
        [InlineData(ErrorCodes.UnAuthorized, 401)]
        [InlineData(ErrorCodes.Forbidden, 403)]
        [InlineData(ErrorCodes.NotFound, 404)]
        [InlineData(ErrorCodes.RequestTimeOut, 408)]
        [InlineData(ErrorCodes.Conflict, 409)]
        [InlineData(ErrorCodes.PreconditionFailed, 412)]
        [InlineData(ErrorCodes.UnsupportedMediaType, 415)]
        [InlineData(ErrorCodes.UnprocessableEntity, 422)]
        [InlineData(ErrorCodes.InternalServerError, 500)]
        [InlineData(ErrorCodes.AlreadyExist, -99)]
        [InlineData(ErrorCodes.NoRowsAffected, 0)]
        [InlineData(ErrorCodes.NotExist, -1)]
        public void Code_Constant_HasTheDocumentedValue(int actual, int expected)
        {
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Codes_AllConstants_AreDistinct()
        {
            int[] values = [.. typeof(ErrorCodes)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => (int)field.GetRawConstantValue()!)];

            Assert.Equal(values.Length, values.Distinct().Count());
        }
    }
}
