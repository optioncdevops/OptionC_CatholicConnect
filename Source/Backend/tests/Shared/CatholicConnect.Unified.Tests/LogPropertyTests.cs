namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="Constant.LogProperty"/>: the Serilog property names that the audit-log tables read. Changing a value
    /// changes the column mapping, so the exact text is part of the contract.
    /// </summary>
    public class LogPropertyTests
    {
        [Theory]
        [InlineData(Constant.LogProperty.UserId, "UserId")]
        [InlineData(Constant.LogProperty.ControllerName, "ControllerName")]
        [InlineData(Constant.LogProperty.ActionName, "ActionName")]
        [InlineData(Constant.LogProperty.ChangeData, "ChangeData")]
        [InlineData(Constant.LogProperty.AuditMessage, "AuditMessage")]
        [InlineData(Constant.LogProperty.AnonymousUser, "Anonymous")]
        public void Property_Constant_HasTheDocumentedName(string actual, string expected)
        {
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Property_AllConstants_AreFilledAndDistinct()
        {
            string[] values = [.. typeof(Constant.LogProperty)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => (string)field.GetRawConstantValue()!)];

            Assert.All(values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
            Assert.Equal(values.Length, values.Distinct().Count());
        }
    }
}
