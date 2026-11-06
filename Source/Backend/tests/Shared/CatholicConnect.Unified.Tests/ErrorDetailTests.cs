namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ErrorDetail"/>: one field-level error of a response.
    /// </summary>
    public class ErrorDetailTests
    {
        [Fact]
        public void New_FieldAndMessage_AreStoredOnTheProperties()
        {
            var detail = new ErrorDetail("Email", "Email is not valid.");

            Assert.Equal("Email", detail.Field);
            Assert.Equal("Email is not valid.", detail.Message);
        }

        [Fact]
        public void Properties_Assigned_AreReplaced()
        {
            var detail = new ErrorDetail("A", "b") { Field = "C", Message = "d" };

            Assert.Equal("C", detail.Field);
            Assert.Equal("d", detail.Message);
        }
    }
}
