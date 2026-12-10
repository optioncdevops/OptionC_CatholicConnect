namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the associated-data overloads of <see cref="HashEncryption"/> (AES-GCM AAD): a value bound to an owner only decrypts for that owner, the wire format is the one of the overloads with no
    /// associated data, and the old overloads keep reading values made without it.
    /// </summary>
    public class HashEncryptionAssociatedDataTests
    {
        /// <summary>
        /// A value made with associated data decrypts with the same data and fails with other data, with none or with a changed text; the data is case sensitive.
        /// </summary>
        [Fact]
        public void EncryptDecrypt_WithAssociatedData_OnlyOpensForTheSameData()
        {
            string key = HashEncryption.GenerateKey();
            string cipher = HashEncryption.Encrypt("secret value", key, "owner|5|1");

            Assert.Equal("secret value", HashEncryption.Decrypt(cipher, key, "owner|5|1"));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(cipher, key, "owner|6|1"));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(cipher, key, "OWNER|5|1"));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(cipher, key, null));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(cipher, key));
        }

        /// <summary>
        /// A null or empty associated data is the same as none: the old two-argument overloads and the new ones read each other's values, so rows made before the binding stay readable.
        /// </summary>
        /// <param name="data">The associated data.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void EncryptDecrypt_NoAssociatedData_IsTheOldFormat(string? data)
        {
            string key = HashEncryption.GenerateKey();
            string old = HashEncryption.Encrypt("legacy value", key);
            string made = HashEncryption.Encrypt("new value", key, data);

            Assert.Equal("legacy value", HashEncryption.Decrypt(old, key, data));
            Assert.Equal("new value", HashEncryption.Decrypt(made, key));
        }

        /// <summary>
        /// The associated data is not part of the stored value: the payload has the same size as without it, and two encryptions with the same data differ.
        /// </summary>
        [Fact]
        public void Encrypt_WithAssociatedData_AddsNothingToThePayloadAndUsesANewNonce()
        {
            string key = HashEncryption.GenerateKey();
            string bound = HashEncryption.Encrypt("12345", key, "owner|5|1");
            string plain = HashEncryption.Encrypt("12345", key);

            Assert.Equal(plain.Length, bound.Length);
            Assert.NotEqual(bound, HashEncryption.Encrypt("12345", key, "owner|5|1"));
        }

        /// <summary>
        /// A tampered value still fails, a wrong key fails and a wrong key size is refused.
        /// </summary>
        [Fact]
        public void Decrypt_TamperedOrWrongKey_Fails()
        {
            string key = HashEncryption.GenerateKey();
            byte[] payload = System.Buffers.Text.Base64Url.DecodeFromChars(HashEncryption.Encrypt("text to protect", key, "owner|1|1"));
            payload[^1] ^= 0x01;
            string tampered = System.Buffers.Text.Base64Url.EncodeToString(payload);

            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(tampered, key, "owner|1|1"));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(HashEncryption.Encrypt("text", key, "a"), HashEncryption.GenerateKey(), "a"));
            Assert.Throws<ArgumentException>(() => HashEncryption.Encrypt("text", Convert.ToBase64String(new byte[24]), "a"));
        }
    }
}
