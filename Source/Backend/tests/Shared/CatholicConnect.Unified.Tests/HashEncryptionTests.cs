namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="HashEncryption"/>: password hashing, SHA-256, random tokens and AES-256-GCM encryption.
    /// </summary>
    public class HashEncryptionTests
    {
        private const string Password = "Correct Horse 9!";

        private static readonly string _storedHash = HashEncryption.HashPassword(Password);

        [Fact]
        public void HashPassword_Password_ReturnsSelfDescribingFourPartText()
        {
            string[] parts = _storedHash.Split('.');

            Assert.Equal(4, parts.Length);
            Assert.Equal("v1", parts[0]);
            Assert.Equal("600000", parts[1]);
            Assert.Equal(16, Convert.FromBase64String(parts[2]).Length);
            Assert.Equal(32, Convert.FromBase64String(parts[3]).Length);
        }

        [Fact]
        public void HashPassword_SamePasswordTwice_ReturnsDifferentHashesBecauseOfTheSalt()
        {
            Assert.NotEqual(_storedHash, HashEncryption.HashPassword(Password));
        }

        [Fact]
        public void HashPassword_Password_DoesNotContainThePassword()
        {
            Assert.DoesNotContain(Password, _storedHash, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void HashPassword_NullOrEmpty_Throws(string? password)
        {
            Assert.ThrowsAny<ArgumentException>(() => HashEncryption.HashPassword(password!));
        }

        [Fact]
        public void VerifyPassword_CorrectPassword_ReturnsTrue()
        {
            Assert.True(HashEncryption.VerifyPassword(_storedHash, Password));
        }

        [Fact]
        public void VerifyPassword_WrongPassword_ReturnsFalse()
        {
            Assert.False(HashEncryption.VerifyPassword(_storedHash, "Correct Horse 9?"));
        }

        [Fact]
        public void VerifyPassword_PasswordWithDifferentCase_ReturnsFalse()
        {
            Assert.False(HashEncryption.VerifyPassword(_storedHash, Password.ToUpperInvariant()));
        }

        [Theory]
        [InlineData(null, "pw")]
        [InlineData("", "pw")]
        [InlineData("v1.600000.AAAA.AAAA", null)]
        [InlineData("v1.600000.AAAA.AAAA", "")]
        public void VerifyPassword_MissingHashOrPassword_ReturnsFalse(string? passwordHash, string? password)
        {
            Assert.False(HashEncryption.VerifyPassword(passwordHash!, password!));
        }

        [Theory]
        [InlineData("plain text")]
        [InlineData("v1.600000.AAAA")]
        [InlineData("v1.600000.AAAA.AAAA.AAAA")]
        [InlineData("v2.600000.AAAA.AAAA")]
        [InlineData("V1.600000.AAAA.AAAA")]
        [InlineData("v1.abc.AAAA.AAAA")]
        [InlineData("v1.-5.AAAA.AAAA")]
        [InlineData("v1.0.AAAA.AAAA")]
        [InlineData("v1.10000001.AAAA.AAAA")]
        [InlineData("v1.99999999999.AAAA.AAAA")]
        [InlineData("v1.600000.not-base64!.AAAA")]
        [InlineData("v1.600000.AAAA.not-base64!")]
        public void VerifyPassword_HashInUnknownFormat_ReturnsFalseWithoutThrowing(string passwordHash)
        {
            Assert.False(HashEncryption.VerifyPassword(passwordHash, "pw"));
        }

        [Fact]
        public void VerifyPassword_TamperedHashPart_ReturnsFalse()
        {
            string[] parts = _storedHash.Split('.');
            byte[] hash = Convert.FromBase64String(parts[3]);
            hash[0] ^= 0x01;
            string tampered = string.Join('.', parts[0], parts[1], parts[2], Convert.ToBase64String(hash));

            Assert.False(HashEncryption.VerifyPassword(tampered, Password));
        }

        [Fact]
        public void VerifyPassword_TamperedSalt_ReturnsFalse()
        {
            string[] parts = _storedHash.Split('.');
            byte[] salt = Convert.FromBase64String(parts[2]);
            salt[0] ^= 0x01;
            string tampered = string.Join('.', parts[0], parts[1], Convert.ToBase64String(salt), parts[3]);

            Assert.False(HashEncryption.VerifyPassword(tampered, Password));
        }

        [Fact]
        public void Sha256Hex_KnownValue_ReturnsLowerCaseHex()
        {
            Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", HashEncryption.Sha256Hex("abc"));
        }

        [Fact]
        public void Sha256Hex_EmptyText_ReturnsTheHashOfNothing()
        {
            Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", HashEncryption.Sha256Hex(string.Empty));
        }

        [Fact]
        public void Sha256Hex_UnicodeText_IsComputedOverUtf8()
        {
            string text = "Régión ✓";
            string expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

            Assert.Equal(expected, HashEncryption.Sha256Hex(text));
        }

        [Fact]
        public void Sha256Hex_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HashEncryption.Sha256Hex(null!));
        }

        [Fact]
        public void CreateToken_Default_Returns64LowerCaseHexCharacters()
        {
            Assert.Matches("^[0-9a-f]{64}$", HashEncryption.CreateToken());
        }

        [Fact]
        public void CreateToken_SixteenBytes_Returns32Characters()
        {
            Assert.Equal(32, HashEncryption.CreateToken(16).Length);
        }

        [Theory]
        [InlineData(15)]
        [InlineData(0)]
        [InlineData(-1)]
        public void CreateToken_LessThanSixteenBytes_ThrowsArgumentOutOfRangeException(int byteLength)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HashEncryption.CreateToken(byteLength));
        }

        [Fact]
        public void CreateToken_CalledTwice_ReturnsDifferentTokens()
        {
            Assert.NotEqual(HashEncryption.CreateToken(), HashEncryption.CreateToken());
        }

        [Fact]
        public void GenerateKey_Key_IsBase64Of32Bytes()
        {
            Assert.Equal(32, Convert.FromBase64String(HashEncryption.GenerateKey()).Length);
        }

        [Fact]
        public void GenerateKey_CalledTwice_ReturnsDifferentKeys()
        {
            Assert.NotEqual(HashEncryption.GenerateKey(), HashEncryption.GenerateKey());
        }

        [Theory]
        [InlineData("grant 42")]
        [InlineData("")]
        [InlineData("Régión — Salesians of Don Bosco ✓")]
        public void Encrypt_ThenDecrypt_ReturnsTheOriginalText(string plainText)
        {
            string key = HashEncryption.GenerateKey();

            string cipher = HashEncryption.Encrypt(plainText, key);

            Assert.Equal(plainText, HashEncryption.Decrypt(cipher, key));
        }

        [Fact]
        public void Encrypt_Text_ReturnsUrlSafeTextWithoutThePlainText()
        {
            string key = HashEncryption.GenerateKey();

            string cipher = HashEncryption.Encrypt("secret value", key);

            Assert.Matches("^[A-Za-z0-9_-]+$", cipher);
            Assert.DoesNotContain("secret", cipher, StringComparison.Ordinal);
        }

        [Fact]
        public void Encrypt_SameTextTwice_ReturnsDifferentCipherTextBecauseOfTheNonce()
        {
            string key = HashEncryption.GenerateKey();

            Assert.NotEqual(HashEncryption.Encrypt("same", key), HashEncryption.Encrypt("same", key));
        }

        [Fact]
        public void Encrypt_Text_CipherLengthIsNonceTagAndText()
        {
            string key = HashEncryption.GenerateKey();

            byte[] payload = Convert.FromBase64String(CommonMethods.FromBase64Url(HashEncryption.Encrypt("12345", key)));

            Assert.Equal(12 + 16 + 5, payload.Length);
        }

        [Fact]
        public void Encrypt_NullText_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HashEncryption.Encrypt(null!, HashEncryption.GenerateKey()));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Encrypt_MissingKey_ThrowsArgumentException(string? key)
        {
            Assert.ThrowsAny<ArgumentException>(() => HashEncryption.Encrypt("text", key!));
        }

        [Fact]
        public void Encrypt_KeyOfWrongSize_ThrowsArgumentExceptionWithTheCatalogText()
        {
            string shortKey = Convert.ToBase64String(new byte[16]);

            var exception = Assert.Throws<ArgumentException>(() => HashEncryption.Encrypt("text", shortKey));

            Assert.Equal("base64Key", exception.ParamName);
            Assert.Contains(ExceptionMessages.EncryptionKeyWrongSize.Replace("{0}", "32", StringComparison.Ordinal), exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Encrypt_KeyThatIsNotBase64_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => HashEncryption.Encrypt("text", "not base64 !!"));
        }

        [Fact]
        public void Decrypt_KeyOfWrongSize_ThrowsArgumentException()
        {
            string key = HashEncryption.GenerateKey();
            string cipher = HashEncryption.Encrypt("text", key);

            Assert.Throws<ArgumentException>(() => HashEncryption.Decrypt(cipher, Convert.ToBase64String(new byte[24])));
        }

        [Fact]
        public void Decrypt_WrongKey_ThrowsCryptographicException()
        {
            string cipher = HashEncryption.Encrypt("text", HashEncryption.GenerateKey());

            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(cipher, HashEncryption.GenerateKey()));
        }

        [Fact]
        public void Decrypt_TamperedCipherText_ThrowsCryptographicException()
        {
            string key = HashEncryption.GenerateKey();
            byte[] payload = Convert.FromBase64String(CommonMethods.FromBase64Url(HashEncryption.Encrypt("a longer text to protect", key)));
            payload[^1] ^= 0x01;
            string tampered = CommonMethods.ToBase64Url(Convert.ToBase64String(payload));

            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(tampered, key));
        }

        [Fact]
        public void Decrypt_TamperedNonce_ThrowsCryptographicException()
        {
            string key = HashEncryption.GenerateKey();
            byte[] payload = Convert.FromBase64String(CommonMethods.FromBase64Url(HashEncryption.Encrypt("text", key)));
            payload[0] ^= 0x01;
            string tampered = CommonMethods.ToBase64Url(Convert.ToBase64String(payload));

            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(tampered, key));
        }

        [Fact]
        public void Decrypt_PayloadShorterThanNonceAndTag_ThrowsCryptographicExceptionWithTheCatalogText()
        {
            string tooShort = CommonMethods.ToBase64Url(Convert.ToBase64String(new byte[10]));

            var exception = Assert.Throws<CryptographicException>(() => HashEncryption.Decrypt(tooShort, HashEncryption.GenerateKey()));

            Assert.Equal(ExceptionMessages.EncryptedValueTooShort, exception.Message);
        }

        [Fact]
        public void Decrypt_NullCipherText_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HashEncryption.Decrypt(null!, HashEncryption.GenerateKey()));
        }

        [Fact]
        public void Decrypt_EmptyCipherText_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => HashEncryption.Decrypt(string.Empty, HashEncryption.GenerateKey()));
        }

        [Fact]
        public void Sha256Bytes_Text_IsTheRawSha256OfItsUtf8Bytes()
        {
            byte[] hash = HashEncryption.Sha256Bytes("{\"fields\":{\"title\":\"Café\"}}");

            Assert.Equal(32, hash.Length);
            Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes("{\"fields\":{\"title\":\"Café\"}}")), hash);
            Assert.Equal(HashEncryption.Sha256Hex("abc"), Convert.ToHexStringLower(HashEncryption.Sha256Bytes("abc")));
            Assert.NotEqual(hash, HashEncryption.Sha256Bytes("{\"fields\":{\"title\":\"Cafe\"}}"));
        }

        [Fact]
        public void Sha256Bytes_NullText_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HashEncryption.Sha256Bytes(null!));
        }
    }
}
