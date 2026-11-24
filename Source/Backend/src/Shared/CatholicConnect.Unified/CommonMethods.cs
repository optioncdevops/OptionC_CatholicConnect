namespace CatholicConnect.Unified
{
    /// <summary>
    /// General-purpose helpers shared by all services: JSON, URL-safe Base64, file names, random values and age.
    /// Hashing and encryption are in <see cref="HashEncryption"/>; type conversion and date formatting are in <see cref="ConversionHelper"/>.
    /// </summary>
    public static class CommonMethods
    {
        private const string UpperCase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string LowerCase = "abcdefghijklmnopqrstuvwxyz";
        private const string Digits = "0123456789";
        private const string Symbols = "!@#$%^&*()-_=+<>?";
        private const int MinimumPasswordLength = 4;

        /// <summary>
        /// Serializes an object to JSON with Newtonsoft.Json.
        /// </summary>
        /// <typeparam name="T">Type of the object.</typeparam>
        /// <param name="objectValue">Object to serialize.</param>
        /// <returns>The JSON text.</returns>
        public static string SerializeObject<T>(T objectValue)
        {
            return JsonConvert.SerializeObject(objectValue);
        }

        /// <summary>
        /// Deserializes JSON text with Newtonsoft.Json.
        /// </summary>
        /// <typeparam name="T">Type to create.</typeparam>
        /// <param name="objectValue">JSON text; null or empty gives the default value.</param>
        /// <returns>The object, or default when the text is empty.</returns>
        public static T? DeserializeObject<T>(string? objectValue)
        {
            if (string.IsNullOrEmpty(objectValue))
            {
                return default;
            }

            return JsonConvert.DeserializeObject<T>(objectValue);
        }

        /// <summary>
        /// Deserializes JSON text with Newtonsoft.Json without throwing when the text is not JSON of the expected shape.
        /// </summary>
        /// <typeparam name="T">Type to create.</typeparam>
        /// <param name="objectValue">JSON text; null or empty gives false.</param>
        /// <param name="value">The object when the text was read, otherwise the default value.</param>
        /// <returns>True when the text was read into an object; false for an empty text, a text that is not JSON (for example an HTML error page) or JSON of another shape.</returns>
        public static bool TryDeserializeObject<T>(string? objectValue, out T? value)
        {
            value = default;
            if (string.IsNullOrWhiteSpace(objectValue))
            {
                return false;
            }

            try
            {
                value = JsonConvert.DeserializeObject<T>(objectValue);
                return value is not null;
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads a whole text file.
        /// </summary>
        /// <param name="filePath">Path of the file.</param>
        /// <returns>The file text, or an empty string when the file does not exist.</returns>
        public static string ReadFile(string filePath)
        {
            return File.Exists(filePath) ? File.ReadAllText(filePath) : string.Empty;
        }

        /// <summary>
        /// Turns standard Base64 into the URL-safe form (no '+', '/' or '=' characters).
        /// </summary>
        /// <param name="base64">Standard Base64 text.</param>
        /// <returns>The URL-safe text.</returns>
        public static string ToBase64Url(string base64)
        {
            ArgumentNullException.ThrowIfNull(base64);

            return base64.Replace('+', '-').Replace('/', '_').Replace("=", string.Empty, StringComparison.Ordinal);
        }

        /// <summary>
        /// Turns URL-safe Base64 back into standard Base64 with padding.
        /// </summary>
        /// <param name="base64Url">URL-safe Base64 text.</param>
        /// <returns>The standard Base64 text.</returns>
        public static string FromBase64Url(string base64Url)
        {
            ArgumentNullException.ThrowIfNull(base64Url);

            string base64 = base64Url.Replace('-', '+').Replace('_', '/');
            return base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
        }

        /// <summary>
        /// Builds a unique file name from a GUID and the current UTC time.
        /// </summary>
        /// <param name="fileExtension">Extension including the dot, for example ".pdf".</param>
        /// <returns>The file name.</returns>
        public static string GenerateUniqueFileName(string fileExtension)
        {
            ArgumentNullException.ThrowIfNull(fileExtension);

            return $"{Guid.NewGuid():N}_{DateTime.UtcNow:yyyyMMddHHmmssfff}{fileExtension}";
        }

        /// <summary>
        /// Generates a numeric one-time code with a cryptographically secure random generator.
        /// </summary>
        /// <param name="digits">Number of digits (at least 1).</param>
        /// <returns>The code, including leading zeros.</returns>
        public static string GenerateOtp(int digits)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(digits, 1);

            char[] code = new char[digits];
            for (int index = 0; index < code.Length; index++)
            {
                code[index] = (char)('0' + RandomNumberGenerator.GetInt32(10));
            }

            return new string(code);
        }

        /// <summary>
        /// Generates a random password that has at least one upper-case letter, lower-case letter, digit and symbol.
        /// </summary>
        /// <param name="length">Password length (at least 4).</param>
        /// <returns>The password.</returns>
        public static string GenerateRandomPassword(int length = 12)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(length, MinimumPasswordLength);

            const string allCharacters = UpperCase + LowerCase + Digits + Symbols;
            char[] password = new char[length];
            password[0] = PickCharacter(UpperCase);
            password[1] = PickCharacter(LowerCase);
            password[2] = PickCharacter(Digits);
            password[3] = PickCharacter(Symbols);
            for (int index = MinimumPasswordLength; index < password.Length; index++)
            {
                password[index] = PickCharacter(allCharacters);
            }

            RandomNumberGenerator.Shuffle(password.AsSpan());
            return new string(password);
        }

        /// <summary>
        /// Converts an active flag to text.
        /// </summary>
        /// <param name="status">The flag; null means unknown.</param>
        /// <returns>"Active", "Inactive" or "Unknown".</returns>
        public static string GetActiveStatus(bool? status)
        {
            if (status.HasValue)
            {
                return status.Value ? "Active" : "Inactive";
            }

            return "Unknown";
        }

        /// <summary>
        /// Calculates an age in whole years as of today (UTC).
        /// </summary>
        /// <param name="birthDate">Date of birth.</param>
        /// <returns>The age in years.</returns>
        public static int CalculateAge(DateOnly birthDate)
        {
            return CalculateAge(birthDate, DateOnly.FromDateTime(DateTime.UtcNow));
        }

        /// <summary>
        /// Calculates an age in whole years as of the given day. A birthday on 29 February counts on 28 February in non-leap years.
        /// </summary>
        /// <param name="birthDate">Date of birth.</param>
        /// <param name="today">The day the age is measured on.</param>
        /// <returns>The age in years.</returns>
        public static int CalculateAge(DateOnly birthDate, DateOnly today)
        {
            int age = today.Year - birthDate.Year;
            if (today < birthDate.AddYears(age))
            {
                age--;
            }

            return age;
        }

        private static char PickCharacter(string source)
        {
            return source[RandomNumberGenerator.GetInt32(source.Length)];
        }
    }

    /// <summary>
    /// Trims every writable string property of an object; the trimming code is compiled once per type.
    /// </summary>
    public static class ObjectStringTrimmer
    {
        private static readonly ConcurrentDictionary<Type, Action<object>> _cache = new();

        /// <summary>
        /// Replaces each string property of the object with its trimmed value (null stays null).
        /// </summary>
        /// <param name="obj">Object to trim; null is ignored.</param>
        public static void TrimAllStrings(object? obj)
        {
            if (obj is null)
            {
                return;
            }

            _cache.GetOrAdd(obj.GetType(), CreateTrimAction)(obj);
        }

        private static Action<object> CreateTrimAction(Type type)
        {
            var parameter = Expression.Parameter(typeof(object), "obj");
            var typed = Expression.Variable(type, "typedObj");
            var statements = new List<Expression> { Expression.Assign(typed, Expression.Convert(parameter, type)) };

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(candidate => candidate.CanRead && candidate.CanWrite && candidate.PropertyType == typeof(string)))
            {
                var member = Expression.Property(typed, property);
                statements.Add(Expression.Assign(
                    member,
                    Expression.Condition(
                        Expression.Equal(member, Expression.Constant(null, typeof(string))),
                        Expression.Constant(null, typeof(string)),
                        Expression.Call(member, nameof(string.Trim), Type.EmptyTypes))));
            }

            return Expression.Lambda<Action<object>>(Expression.Block([typed], statements), parameter).Compile();
        }
    }
}
