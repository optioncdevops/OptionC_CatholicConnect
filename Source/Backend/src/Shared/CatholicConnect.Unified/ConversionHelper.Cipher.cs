namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversion of encrypted values between the text <see cref="HashEncryption.Encrypt(string, string)"/> returns and the bytes a binary column stores.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Turns the URL-safe Base64 text that <see cref="HashEncryption.Encrypt(string, string)"/> returns into the raw bytes (nonce, authentication tag and cipher text), for a varbinary column.
        /// </summary>
        /// <param name="cipherText">The URL-safe Base64 value returned by <see cref="HashEncryption.Encrypt(string, string)"/>.</param>
        /// <returns>The raw bytes, which decode back to the same text with the URL-safe Base64 encoding before <see cref="HashEncryption.Decrypt(string, string)"/>.</returns>
        /// <exception cref="FormatException">The text is not URL-safe Base64.</exception>
        public static byte[] ToCipherBytes(string cipherText)
        {
            ArgumentException.ThrowIfNullOrEmpty(cipherText);

            return Base64Url.DecodeFromChars(cipherText);
        }

        /// <summary>
        /// Turns the raw bytes of a varbinary column (nonce, authentication tag and cipher text) back into the URL-safe Base64 text that <see cref="HashEncryption.Decrypt(string, string)"/> reads.
        /// </summary>
        /// <param name="cipherBytes">The raw bytes stored by <see cref="ToCipherBytes"/>.</param>
        /// <returns>The URL-safe Base64 text; the inverse of <see cref="ToCipherBytes"/>.</returns>
        /// <exception cref="ArgumentException">The array is empty.</exception>
        public static string ToCipherText(byte[] cipherBytes)
        {
            ArgumentNullException.ThrowIfNull(cipherBytes);
            if (cipherBytes.Length == 0)
            {
                throw new ArgumentException(ExceptionMessages.EncryptedValueTooShort, nameof(cipherBytes));
            }

            return Base64Url.EncodeToString(cipherBytes);
        }
    }
}
