namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for <see cref="AIKeyEncryptionService"/>: the round trip (encrypt, then decrypt with the master key gives the plain key), that the cipher text differs from the plain text and from one
    /// encryption to the next, the owner binding (associated data: a cipher text copied to another account or provider cannot be read), the choice of the master key by its stored identifier
    /// (previous keys from the settings), the reading of keys saved before the binding existed, and the configuration check.
    /// </summary>
    public class AIKeyEncryptionServiceTests
    {
        private const string PlainKey = "sk-test-0123456789-abcdef";

        private static AIKeyBinding Binding(int accountId = 5, int providerId = 1, string? masterKeyId = null)
        {
            return new AIKeyBinding { AccountId = accountId, ProviderId = providerId, MasterKeyId = masterKeyId };
        }

        private static byte[] LegacyCipher(string masterKey)
        {
            return ConversionHelper.ToCipherBytes(HashEncryption.Encrypt(PlainKey, masterKey));
        }

        /// <summary>
        /// Encrypt then Decrypt equals the plain key, the cipher text is not the plain text, and it is bound to the owner: it opens with the owner's associated data and not without it.
        /// </summary>
        [Fact]
        public void Encrypt_PlainKey_RoundTripsBoundToTheOwner()
        {
            var options = TestSecurity.Configured();
            var service = new AIKeyEncryptionService(options);

            byte[] cipher = service.Encrypt(PlainKey, Binding());
            string text = System.Buffers.Text.Base64Url.EncodeToString(cipher);

            Assert.Equal(PlainKey, HashEncryption.Decrypt(text, options.Value.MasterKey, "AIKey|5|1|" + TestSecurity.MasterKeyId));
            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(text, options.Value.MasterKey));
            Assert.NotEqual(System.Text.Encoding.UTF8.GetBytes(PlainKey), cipher);
            Assert.True(cipher.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(PlainKey)) < 0);
            Assert.True(cipher.Length > System.Text.Encoding.UTF8.GetByteCount(PlainKey));
        }

        /// <summary>
        /// Two encryptions of the same key differ (a new nonce each time).
        /// </summary>
        [Fact]
        public void Encrypt_SameKeyTwice_GivesDifferentCipherText()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());

            Assert.NotEqual(service.Encrypt(PlainKey, Binding()), service.Encrypt(PlainKey, Binding()));
        }

        /// <summary>
        /// Another master key cannot decrypt the cipher text.
        /// </summary>
        [Fact]
        public void Encrypt_DecryptedWithAnotherMasterKey_Fails()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());
            byte[] cipher = service.Encrypt(PlainKey, Binding());

            Assert.ThrowsAny<CryptographicException>(() => HashEncryption.Decrypt(System.Buffers.Text.Base64Url.EncodeToString(cipher), HashEncryption.GenerateKey(), "AIKey|5|1|" + TestSecurity.MasterKeyId));
        }

        /// <summary>
        /// The master key id comes from the settings.
        /// </summary>
        [Fact]
        public void MasterKeyId_ComesFromTheSettings()
        {
            Assert.Equal(TestSecurity.MasterKeyId, new AIKeyEncryptionService(TestSecurity.Configured()).MasterKeyId);
        }

        /// <summary>
        /// A valid 256-bit key makes the service configured; a missing, placeholder, malformed, too short or too long key does not.
        /// </summary>
        /// <param name="masterKey">The master key text.</param>
        /// <param name="expected">Whether the service is configured.</param>
        [Theory]
        [InlineData("", false)]
        [InlineData("<set-locally>", false)]
        [InlineData("not base64 !!", false)]
        [InlineData("AAAA", false)]
        public void IsConfigured_InvalidKey_IsFalse(string masterKey, bool expected)
        {
            Assert.Equal(expected, new AIKeyEncryptionService(TestSecurity.With(masterKey)).IsConfigured);
        }

        /// <summary>
        /// A 256-bit key is configured; 128-bit and 512-bit keys are not.
        /// </summary>
        [Fact]
        public void IsConfigured_ValidAndWrongSizeKeys_AreTold()
        {
            Assert.True(new AIKeyEncryptionService(TestSecurity.Configured()).IsConfigured);
            Assert.False(new AIKeyEncryptionService(TestSecurity.With(Convert.ToBase64String(new byte[16]))).IsConfigured);
            Assert.False(new AIKeyEncryptionService(TestSecurity.With(Convert.ToBase64String(new byte[64]))).IsConfigured);
        }

        /// <summary>
        /// A master key id that is empty or longer than its column is not configured.
        /// </summary>
        [Fact]
        public void IsConfigured_BadMasterKeyId_IsFalse()
        {
            var empty = Options.Create(new AIAssistantSecuritySetting { MasterKey = HashEncryption.GenerateKey(), MasterKeyId = " " });
            var tooLong = Options.Create(new AIAssistantSecuritySetting { MasterKey = HashEncryption.GenerateKey(), MasterKeyId = new string('k', AICustomerApiKeyLimits.MasterKeyIdMaxLength + 1) });

            Assert.False(new AIKeyEncryptionService(empty).IsConfigured);
            Assert.False(new AIKeyEncryptionService(tooLong).IsConfigured);
        }

        /// <summary>
        /// Encrypting without a configured master key throws with the catalog text, which holds no key.
        /// </summary>
        [Fact]
        public void Encrypt_NotConfigured_ThrowsWithTheCatalogMessageOnly()
        {
            var service = new AIKeyEncryptionService(TestSecurity.With("<set-locally>"));

            var error = Assert.Throws<InvalidOperationException>(() => service.Encrypt(PlainKey, Binding()));

            Assert.Equal(AICustomerKeyMessages.EncryptionKeyNotConfigured, error.Message);
            Assert.DoesNotContain(PlainKey, error.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// An empty plain key and a missing binding are refused.
        /// </summary>
        [Fact]
        public void Encrypt_EmptyKeyOrNoBinding_Throws()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());

            Assert.Throws<ArgumentException>(() => service.Encrypt(string.Empty, Binding()));
            Assert.Throws<ArgumentNullException>(() => service.Encrypt(PlainKey, null!));
        }

        /// <summary>
        /// Decrypt returns the plain key of bytes made by Encrypt for the same owner, with and without the stored master key identifier of the current key.
        /// </summary>
        [Fact]
        public void Decrypt_BytesFromEncrypt_ReturnsThePlainKey()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());
            byte[] cipher = service.Encrypt(PlainKey, Binding());

            Assert.Equal(PlainKey, service.Decrypt(cipher, Binding()));
            Assert.Equal(PlainKey, service.Decrypt(cipher, Binding(masterKeyId: TestSecurity.MasterKeyId)));
            Assert.Equal(PlainKey, service.Decrypt(cipher, Binding(masterKeyId: "  " + TestSecurity.MasterKeyId + " ")));
        }

        /// <summary>
        /// A cipher text copied to the row of another account or another provider cannot be read there, and neither can one read as if made by another master key identifier.
        /// </summary>
        [Fact]
        public void Decrypt_CipherTextCopiedToAnotherOwner_IsRefused()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());
            byte[] cipher = service.Encrypt(PlainKey, Binding(accountId: 5, providerId: 1));

            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(cipher, Binding(accountId: 6, providerId: 1)));
            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(cipher, Binding(accountId: 5, providerId: 2)));
        }

        /// <summary>
        /// A cipher text made with another master key, one that was changed, one that is too short and one that is null cannot be read.
        /// </summary>
        [Fact]
        public void Decrypt_WrongMasterKeyTamperedShortOrNull_IsRefused()
        {
            var service = new AIKeyEncryptionService(TestSecurity.Configured());
            byte[] cipher = service.Encrypt(PlainKey, Binding());
            byte[] tampered = [.. cipher];
            tampered[^1] ^= 0x01;

            Assert.ThrowsAny<CryptographicException>(() => new AIKeyEncryptionService(TestSecurity.Configured()).Decrypt(cipher, Binding()));
            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt(tampered, Binding()));
            Assert.ThrowsAny<CryptographicException>(() => service.Decrypt([1, 2, 3], Binding()));
            Assert.Throws<ArgumentNullException>(() => service.Decrypt(null!, Binding()));
            Assert.Throws<ArgumentNullException>(() => service.Decrypt(cipher, null!));
        }

        /// <summary>
        /// Without a valid master key Decrypt refuses with a message that holds no key.
        /// </summary>
        [Fact]
        public void Decrypt_MasterKeyNotConfigured_Throws()
        {
            var failure = Assert.Throws<InvalidOperationException>(() => new AIKeyEncryptionService(TestSecurity.With(string.Empty)).Decrypt([1, 2, 3], Binding()));

            Assert.Equal(AICustomerKeyMessages.EncryptionKeyNotConfigured, failure.Message);
        }

        /// <summary>
        /// A key saved before the owner binding existed (no associated data) is still read by default, and is refused once AllowUnboundKeys is false.
        /// </summary>
        [Fact]
        public void Decrypt_KeyWithoutBinding_IsReadOnlyWhileUnboundKeysAreAllowed()
        {
            string masterKey = HashEncryption.GenerateKey();
            byte[] legacy = LegacyCipher(masterKey);
            var allowed = new AIKeyEncryptionService(Options.Create(new AIAssistantSecuritySetting { MasterKey = masterKey, MasterKeyId = TestSecurity.MasterKeyId }));
            var refused = new AIKeyEncryptionService(Options.Create(new AIAssistantSecuritySetting { MasterKey = masterKey, MasterKeyId = TestSecurity.MasterKeyId, AllowUnboundKeys = false }));

            Assert.Equal(PlainKey, allowed.Decrypt(legacy, Binding(masterKeyId: TestSecurity.MasterKeyId)));
            Assert.ThrowsAny<CryptographicException>(() => refused.Decrypt(legacy, Binding(masterKeyId: TestSecurity.MasterKeyId)));
            Assert.Equal(PlainKey, refused.Decrypt(allowed.Encrypt(PlainKey, Binding()), Binding()));
        }

        /// <summary>
        /// The stored master key identifier selects the master key: a key made before a rotation is read with the previous key of the settings, bound or not, and the new key is made with the current one.
        /// </summary>
        [Fact]
        public void Decrypt_KeyOfAPreviousMasterKey_IsReadWithThePreviousKey()
        {
            string oldKey = HashEncryption.GenerateKey();
            var before = new AIKeyEncryptionService(Options.Create(new AIAssistantSecuritySetting { MasterKey = oldKey, MasterKeyId = "k0" }));
            var after = new AIKeyEncryptionService(Options.Create(new AIAssistantSecuritySetting { MasterKey = HashEncryption.GenerateKey(), MasterKeyId = "k1", PreviousKeys = new() { ["k0"] = oldKey } }));
            byte[] bound = before.Encrypt(PlainKey, Binding());
            byte[] unbound = LegacyCipher(oldKey);

            Assert.Equal(PlainKey, after.Decrypt(bound, Binding(masterKeyId: "k0")));
            Assert.Equal(PlainKey, after.Decrypt(unbound, Binding(masterKeyId: "k0")));
            Assert.Equal(PlainKey, after.Decrypt(after.Encrypt(PlainKey, Binding()), Binding(masterKeyId: "k1")));
            Assert.ThrowsAny<CryptographicException>(() => after.Decrypt(bound, Binding(accountId: 9, masterKeyId: "k0")));
        }

        /// <summary>
        /// A stored identifier that is neither the current key nor a supplied previous key, and a previous key that is not a valid 256-bit value, cannot be read: an exception that names no key.
        /// </summary>
        [Fact]
        public void Decrypt_UnknownOrInvalidPreviousKey_ThrowsWithTheCatalogMessageOnly()
        {
            var service = new AIKeyEncryptionService(Options.Create(new AIAssistantSecuritySetting { MasterKey = HashEncryption.GenerateKey(), MasterKeyId = "k1", PreviousKeys = new() { ["k0"] = "AAAA" } }));
            byte[] cipher = service.Encrypt(PlainKey, Binding());

            var unknown = Assert.Throws<InvalidOperationException>(() => service.Decrypt(cipher, Binding(masterKeyId: "k-missing")));
            var invalid = Assert.Throws<InvalidOperationException>(() => service.Decrypt(cipher, Binding(masterKeyId: "k0")));

            Assert.Equal(AICustomerKeyMessages.EncryptionKeyIdUnknown, unknown.Message);
            Assert.Equal(AICustomerKeyMessages.EncryptionKeyIdUnknown, invalid.Message);
        }

        /// <summary>
        /// The settings trim their values, default the master key id, hold no previous key and allow unbound keys until told otherwise.
        /// </summary>
        [Fact]
        public void Setting_TrimsValuesAndHasTheDefaults()
        {
            var setting = new AIAssistantSecuritySetting { MasterKey = "  abc  ", PreviousKeys = new() { [" k0 "] = " value " } };

            Assert.Equal("abc", setting.MasterKey);
            Assert.Equal("k1", setting.MasterKeyId);
            Assert.Equal("value", setting.PreviousKeys["k0"]);
            Assert.Empty(new AIAssistantSecuritySetting().PreviousKeys);
            Assert.True(new AIAssistantSecuritySetting().AllowUnboundKeys);
            Assert.Equal("AIAssistantSecurity", AIAssistantSecuritySetting.SectionName);
        }
    }
}
