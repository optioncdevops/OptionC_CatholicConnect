namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the cipher conversion of <see cref="ConversionHelper"/>: the text <see cref="HashEncryption.Encrypt(string, string)"/> returns becomes the raw bytes of a binary column and back.
    /// </summary>
    public class ConversionHelperCipherTests
    {
        [Fact]
        public void ToCipherBytes_EncryptedText_GivesNonceTagAndCipherBytesThatDecryptBack()
        {
            string key = HashEncryption.GenerateKey();
            string cipherText = HashEncryption.Encrypt("sk-test-0123456789", key);

            byte[] bytes = ConversionHelper.ToCipherBytes(cipherText);

            Assert.Equal(12 + 16 + "sk-test-0123456789".Length, bytes.Length);
            Assert.Equal("sk-test-0123456789", HashEncryption.Decrypt(System.Buffers.Text.Base64Url.EncodeToString(bytes), key));
        }

        [Fact]
        public void ToCipherBytes_PlainText_IsNotFoundInTheBytes()
        {
            byte[] plain = Encoding.UTF8.GetBytes("sk-test-0123456789");

            byte[] bytes = ConversionHelper.ToCipherBytes(HashEncryption.Encrypt("sk-test-0123456789", HashEncryption.GenerateKey()));

            Assert.True(bytes.AsSpan().IndexOf(plain) < 0);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void ToCipherBytes_NullOrEmpty_Throws(string? cipherText)
        {
            Assert.ThrowsAny<ArgumentException>(() => ConversionHelper.ToCipherBytes(cipherText!));
        }

        [Fact]
        public void ToCipherText_BytesFromToCipherBytes_DecryptBackToThePlainKey()
        {
            string key = HashEncryption.GenerateKey();
            byte[] bytes = ConversionHelper.ToCipherBytes(HashEncryption.Encrypt("sk-test-0123456789", key));

            string text = ConversionHelper.ToCipherText(bytes);

            Assert.Equal("sk-test-0123456789", HashEncryption.Decrypt(text, key));
        }

        [Fact]
        public void ToCipherText_EmptyBytes_Throws()
        {
            Assert.Throws<ArgumentException>(() => ConversionHelper.ToCipherText([]));
        }

        [Fact]
        public void ToCipherText_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ConversionHelper.ToCipherText(null!));
        }

        [Fact]
        public void ToCipherBytes_NotBase64Url_Throws()
        {
            Assert.Throws<FormatException>(() => ConversionHelper.ToCipherBytes("not base64 !!"));
        }
    }
}
