namespace CatholicConnect.Unified
{
    /// <summary>
    /// Password hashing, token hashing and symmetric encryption.
    /// Passwords use PBKDF2-SHA256 with a random salt; encryption uses AES-256-GCM with a random nonce per value.
    /// No key is stored in code: the caller passes the encryption key, which comes from configuration or a secret store
    /// (create one with <see cref="GenerateKey"/>).
    /// </summary>
    public static class HashEncryption
    {
        private const string HashVersion = "v1";
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 600_000;
        private const int MaximumIterations = 10_000_000;
        private const int KeySize = 32;
        private const int NonceSize = 12;
        private const int TagSize = 16;

        /// <summary>
        /// Hashes a password with PBKDF2-SHA256 and a new random salt.
        /// </summary>
        /// <param name="password">The password; it must not be empty.</param>
        /// <returns>A self-describing text "v1.{iterations}.{salt}.{hash}" to store in the database.</returns>
        public static string HashPassword(string password)
        {
            ArgumentException.ThrowIfNullOrEmpty(password);

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return $"{HashVersion}.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Checks a password against a hash created by <see cref="HashPassword"/>.
        /// </summary>
        /// <param name="passwordHash">The stored hash text.</param>
        /// <param name="password">The password to check.</param>
        /// <returns>True when the password matches; false for a wrong password or a hash in an unknown format.</returns>
        public static bool VerifyPassword(string passwordHash, string password)
        {
            if (string.IsNullOrEmpty(passwordHash) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            string[] parts = passwordHash.Split('.');
            if (parts.Length != 4
                || parts[0] != HashVersion
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int iterations)
                || iterations is < 1 or > MaximumIterations)
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Computes the SHA-256 hash of a text, for example to store a one-time code or token without keeping the value itself.
        /// </summary>
        /// <param name="value">The text to hash.</param>
        /// <returns>The hash as lower-case hexadecimal.</returns>
        public static string Sha256Hex(string value)
        {
            ArgumentNullException.ThrowIfNull(value);

            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        }

        /// <summary>
        /// Computes the SHA-256 hash of a text as raw bytes, for example to compare a stored payload with the hash taken when it was frozen.
        /// </summary>
        /// <param name="value">The text to hash (UTF-8).</param>
        /// <returns>The 32 bytes of the hash.</returns>
        public static byte[] Sha256Bytes(string value)
        {
            ArgumentNullException.ThrowIfNull(value);

            return SHA256.HashData(Encoding.UTF8.GetBytes(value));
        }

        /// <summary>
        /// Creates a random token from a cryptographically secure generator.
        /// </summary>
        /// <param name="byteLength">Number of random bytes (at least 16).</param>
        /// <returns>The token as lower-case hexadecimal (two characters per byte).</returns>
        public static string CreateToken(int byteLength = 32)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(byteLength, 16);

            return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(byteLength));
        }

        /// <summary>
        /// Creates a new random 256-bit encryption key.
        /// </summary>
        /// <returns>The key as Base64 text, to keep in configuration or a secret store.</returns>
        public static string GenerateKey()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(KeySize));
        }

        /// <summary>
        /// Encrypts a text with AES-256-GCM and no associated data.
        /// </summary>
        /// <param name="plainText">The text to encrypt.</param>
        /// <param name="base64Key">A 256-bit key as Base64 text (see <see cref="GenerateKey"/>).</param>
        /// <returns>URL-safe Base64 of nonce, authentication tag and cipher text; safe to use in a URL.</returns>
        public static string Encrypt(string plainText, string base64Key)
        {
            return Encrypt(plainText, base64Key, null);
        }

        /// <summary>
        /// Encrypts a text with AES-256-GCM and binds it to associated data: the data is not stored and not secret, but the value only decrypts when the same data is given again, so a cipher text
        /// copied to another owner (another row, account or provider) cannot be read there. The wire format is the same as without associated data, so a value made without it stays readable with
        /// <see cref="Decrypt(string, string)"/> and a value made with it is refused by that method.
        /// </summary>
        /// <param name="plainText">The text to encrypt.</param>
        /// <param name="base64Key">A 256-bit key as Base64 text (see <see cref="GenerateKey"/>).</param>
        /// <param name="associatedData">The owner binding as text (its UTF-8 bytes are authenticated), or null or empty for none.</param>
        /// <returns>URL-safe Base64 of nonce, authentication tag and cipher text; safe to use in a URL.</returns>
        public static string Encrypt(string plainText, string base64Key, string? associatedData)
        {
            ArgumentNullException.ThrowIfNull(plainText);

            byte[] key = ParseKey(base64Key);
            byte[] plain = Encoding.UTF8.GetBytes(plainText);
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
            byte[] cipher = new byte[plain.Length];
            byte[] tag = new byte[TagSize];

            using (var aes = new AesGcm(key, TagSize))
            {
                aes.Encrypt(nonce, plain, cipher, tag, string.IsNullOrEmpty(associatedData) ? [] : Encoding.UTF8.GetBytes(associatedData));
            }

            byte[] payload = new byte[NonceSize + TagSize + cipher.Length];
            nonce.CopyTo(payload, 0);
            tag.CopyTo(payload, NonceSize);
            cipher.CopyTo(payload, NonceSize + TagSize);
            return Base64Url.EncodeToString(payload);
        }

        /// <summary>
        /// Decrypts a value created by <see cref="Encrypt(string, string)"/> (no associated data).
        /// </summary>
        /// <param name="cipherText">The URL-safe Base64 value.</param>
        /// <param name="base64Key">The key that was used to encrypt, as Base64 text.</param>
        /// <returns>The original text.</returns>
        /// <exception cref="CryptographicException">The value is too short, was changed, or the key is wrong.</exception>
        public static string Decrypt(string cipherText, string base64Key)
        {
            return Decrypt(cipherText, base64Key, null);
        }

        /// <summary>
        /// Decrypts a value created by <see cref="Encrypt(string, string, string)"/> with the same associated data.
        /// </summary>
        /// <param name="cipherText">The URL-safe Base64 value.</param>
        /// <param name="base64Key">The key that was used to encrypt, as Base64 text.</param>
        /// <param name="associatedData">The owner binding used when the value was encrypted, or null or empty for none.</param>
        /// <returns>The original text.</returns>
        /// <exception cref="CryptographicException">The value is too short, was changed, was made for another owner, or the key is wrong.</exception>
        public static string Decrypt(string cipherText, string base64Key, string? associatedData)
        {
            ArgumentException.ThrowIfNullOrEmpty(cipherText);

            byte[] key = ParseKey(base64Key);
            byte[] payload = Base64Url.DecodeFromChars(cipherText);
            if (payload.Length < NonceSize + TagSize)
            {
                throw new CryptographicException(ExceptionMessages.EncryptedValueTooShort);
            }

            byte[] plain = new byte[payload.Length - NonceSize - TagSize];
            using (var aes = new AesGcm(key, TagSize))
            {
                aes.Decrypt(
                    payload.AsSpan(0, NonceSize),
                    payload.AsSpan(NonceSize + TagSize),
                    payload.AsSpan(NonceSize, TagSize),
                    plain,
                    string.IsNullOrEmpty(associatedData) ? [] : Encoding.UTF8.GetBytes(associatedData));
            }

            return Encoding.UTF8.GetString(plain);
        }

        private static byte[] ParseKey(string base64Key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(base64Key);

            byte[] key = Convert.FromBase64String(base64Key);
            if (key.Length != KeySize)
            {
                throw new ArgumentException(ExceptionMessages.EncryptionKeyWrongSize.Replace("{0}", KeySize.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal), nameof(base64Key));
            }

            return key;
        }
    }
}
