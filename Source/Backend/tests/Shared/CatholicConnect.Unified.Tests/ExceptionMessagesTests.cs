namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ExceptionMessages"/>: the text of the exceptions thrown by the shared projects.
    /// </summary>
    public class ExceptionMessagesTests
    {
        [Theory]
        [InlineData(nameof(ExceptionMessages.JwtSecurityKeyTooShort))]
        [InlineData(nameof(ExceptionMessages.ConnectionStringMissing))]
        [InlineData(nameof(ExceptionMessages.DocBasePathMissing))]
        [InlineData(nameof(ExceptionMessages.UploadWrittenEmpty))]
        [InlineData(nameof(ExceptionMessages.EncryptionKeyWrongSize))]
        public void Template_WithPlaceholder_HasExactlyOneNumberedPlaceholder(string name)
        {
            string text = GetText(name);

            Assert.Contains("{0}", text, StringComparison.Ordinal);
            Assert.DoesNotContain("{1}", text, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(nameof(ExceptionMessages.JwtSettingMissing))]
        [InlineData(nameof(ExceptionMessages.PathOutsideBaseFolder))]
        [InlineData(nameof(ExceptionMessages.StreamEmpty))]
        [InlineData(nameof(ExceptionMessages.FileInvalid))]
        [InlineData(nameof(ExceptionMessages.TokenUrlNotAbsolute))]
        [InlineData(nameof(ExceptionMessages.EncryptedValueTooShort))]
        public void Message_WithoutPlaceholder_IsPlainText(string name)
        {
            Assert.DoesNotContain("{", GetText(name), StringComparison.Ordinal);
        }

        [Fact]
        public void Messages_AllConstants_AreFilledSentencesAndDistinct()
        {
            string[] values = [.. typeof(ExceptionMessages)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => (string)field.GetRawConstantValue()!)];

            Assert.NotEmpty(values);
            Assert.All(values, value => Assert.EndsWith(".", value, StringComparison.Ordinal));
            Assert.Equal(values.Length, values.Distinct().Count());
        }

        [Fact]
        public void DocBasePathMissing_FilledWithTheSection_NamesTheSettingKey()
        {
            string text = ExceptionMessages.DocBasePathMissing.Replace("{0}", ApplicationFilePathSetting.SectionName, StringComparison.Ordinal);

            Assert.Equal("ApplicationFilePath:Doc_BasePath is not configured.", text);
        }

        private static string GetText(string name)
        {
            return (string)typeof(ExceptionMessages).GetField(name)!.GetRawConstantValue()!;
        }
    }
}
