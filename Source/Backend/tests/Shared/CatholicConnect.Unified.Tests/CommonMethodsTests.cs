namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="CommonMethods"/>: JSON, URL-safe Base64, unique file names, random values and age.
    /// </summary>
    public sealed class CommonMethodsTests: IDisposable
    {
        private const string PasswordSymbols = "!@#$%^&*()-_=+<>?";

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "sdbwg-common-" + Guid.NewGuid().ToString("N"));

        public CommonMethodsTests()
        {
            _ = Directory.CreateDirectory(_folder);
        }

        public void Dispose()
        {
            Directory.Delete(_folder, true);
        }

        [Fact]
        public void SerializeObject_ThenDeserializeObject_RoundTripsTheObject()
        {
            var source = new Sample { Name = "Maria", Count = 3 };

            var copy = CommonMethods.DeserializeObject<Sample>(CommonMethods.SerializeObject(source));

            Assert.NotNull(copy);
            Assert.Equal("Maria", copy.Name);
            Assert.Equal(3, copy.Count);
        }

        [Fact]
        public void SerializeObject_Object_WritesPropertyNamesAsDeclared()
        {
            Assert.Equal(/*lang=json,strict*/ "{\"Name\":\"A\",\"Count\":1}", CommonMethods.SerializeObject(new Sample { Name = "A", Count = 1 }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void DeserializeObject_NullOrEmpty_ReturnsDefault(string? json)
        {
            Assert.Null(CommonMethods.DeserializeObject<Sample>(json));
            Assert.Equal(0, CommonMethods.DeserializeObject<int>(json));
        }

        [Fact]
        public void TryDeserializeObject_ValidJson_ReadsTheObjectIgnoringCase()
        {
            bool read = CommonMethods.TryDeserializeObject<Sample>(/*lang=json,strict*/ "{\"name\":\"A\",\"count\":4}", out var sample);

            Assert.True(read);
            Assert.Equal("A", sample!.Name);
            Assert.Equal(4, sample.Count);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("<html>Bad Gateway</html>")]
        [InlineData("{ not json")]
        [InlineData("[1,2]")]
        [InlineData("null")]
        public void TryDeserializeObject_EmptyOrNotAnObject_ReturnsFalseWithoutThrowing(string? json)
        {
            Assert.False(CommonMethods.TryDeserializeObject<Sample>(json, out var sample));
            Assert.Null(sample);
        }

        [Fact]
        public void DeserializeObject_InvalidJson_Throws()
        {
            Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => CommonMethods.DeserializeObject<Sample>("{ not json"));
        }

        [Fact]
        public void ReadFile_ExistingFile_ReturnsItsText()
        {
            string path = Path.Combine(_folder, "note.txt");
            File.WriteAllText(path, "hello world");

            Assert.Equal("hello world", CommonMethods.ReadFile(path));
        }

        [Fact]
        public void ReadFile_MissingFile_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, CommonMethods.ReadFile(Path.Combine(_folder, "missing.txt")));
        }

        [Fact]
        public void ToBase64Url_StandardBase64_RemovesPaddingAndUnsafeCharacters()
        {
            string standard = Convert.ToBase64String([0xfb, 0xff, 0xfe, 0x01]);

            string url = CommonMethods.ToBase64Url(standard);

            Assert.Equal("+//+AQ==", standard);
            Assert.Equal("-__-AQ", url);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(33)]
        public void FromBase64Url_ValueFromToBase64Url_RestoresStandardBase64(int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < bytes.Length; index++)
            {
                bytes[index] = (byte)(255 - (index * 7));
            }

            string standard = Convert.ToBase64String(bytes);

            Assert.Equal(standard, CommonMethods.FromBase64Url(CommonMethods.ToBase64Url(standard)));
            Assert.Equal(bytes, Convert.FromBase64String(CommonMethods.FromBase64Url(CommonMethods.ToBase64Url(standard))));
        }

        [Fact]
        public void Base64Url_NullInput_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonMethods.ToBase64Url(null!));
            Assert.Throws<ArgumentNullException>(() => CommonMethods.FromBase64Url(null!));
        }

        [Fact]
        public void GenerateUniqueFileName_Extension_ReturnsGuidTimestampAndExtension()
        {
            string name = CommonMethods.GenerateUniqueFileName(".pdf");

            Assert.Matches("^[0-9a-f]{32}_[0-9]{17}\\.pdf$", name);
        }

        [Fact]
        public void GenerateUniqueFileName_CalledTwice_ReturnsDifferentNames()
        {
            Assert.NotEqual(CommonMethods.GenerateUniqueFileName(".txt"), CommonMethods.GenerateUniqueFileName(".txt"));
        }

        [Fact]
        public void GenerateUniqueFileName_NullExtension_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => CommonMethods.GenerateUniqueFileName(null!));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(6)]
        [InlineData(20)]
        public void GenerateOtp_Digits_ReturnsThatManyDigitCharacters(int digits)
        {
            for (int attempt = 0; attempt < 25; attempt++)
            {
                string code = CommonMethods.GenerateOtp(digits);

                Assert.Equal(digits, code.Length);
                Assert.All(code, character => Assert.InRange(character, '0', '9'));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void GenerateOtp_LessThanOneDigit_ThrowsArgumentOutOfRangeException(int digits)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CommonMethods.GenerateOtp(digits));
        }

        [Fact]
        public void GenerateOtp_ManyCodes_AreNotAllEqual()
        {
            var codes = new HashSet<string>();
            for (int attempt = 0; attempt < 20; attempt++)
            {
                _ = codes.Add(CommonMethods.GenerateOtp(10));
            }

            Assert.True(codes.Count > 1);
        }

        [Fact]
        public void GenerateRandomPassword_Default_IsTwelveCharacters()
        {
            Assert.Equal(12, CommonMethods.GenerateRandomPassword().Length);
        }

        [Theory]
        [InlineData(4)]
        [InlineData(12)]
        [InlineData(64)]
        public void GenerateRandomPassword_Length_HasEveryCharacterClassAndOnlyAllowedCharacters(int length)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                string password = CommonMethods.GenerateRandomPassword(length);

                Assert.Equal(length, password.Length);
                Assert.Contains(password, char.IsAsciiLetterUpper);
                Assert.Contains(password, char.IsAsciiLetterLower);
                Assert.Contains(password, char.IsAsciiDigit);
                Assert.Contains(password, character => PasswordSymbols.Contains(character, StringComparison.Ordinal));
                Assert.All(password, character => Assert.True(char.IsAsciiLetterOrDigit(character) || PasswordSymbols.Contains(character, StringComparison.Ordinal)));
            }
        }

        [Theory]
        [InlineData(3)]
        [InlineData(0)]
        [InlineData(-1)]
        public void GenerateRandomPassword_LessThanFourCharacters_ThrowsArgumentOutOfRangeException(int length)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CommonMethods.GenerateRandomPassword(length));
        }

        [Fact]
        public void GenerateRandomPassword_CalledTwice_ReturnsDifferentPasswords()
        {
            Assert.NotEqual(CommonMethods.GenerateRandomPassword(32), CommonMethods.GenerateRandomPassword(32));
        }

        [Fact]
        public void GetActiveStatus_True_ReturnsActive()
        {
            Assert.Equal("Active", CommonMethods.GetActiveStatus(true));
        }

        [Fact]
        public void GetActiveStatus_False_ReturnsInactive()
        {
            Assert.Equal("Inactive", CommonMethods.GetActiveStatus(false));
        }

        [Fact]
        public void GetActiveStatus_Null_ReturnsUnknown()
        {
            Assert.Equal("Unknown", CommonMethods.GetActiveStatus(null));
        }

        [Theory]
        [InlineData(2000, 6, 15, 2024, 6, 14, 23)]
        [InlineData(2000, 6, 15, 2024, 6, 15, 24)]
        [InlineData(2000, 6, 15, 2024, 6, 16, 24)]
        [InlineData(2000, 6, 15, 2000, 6, 15, 0)]
        [InlineData(2000, 12, 31, 2001, 1, 1, 0)]
        [InlineData(2000, 2, 29, 2023, 2, 27, 22)]
        [InlineData(2000, 2, 29, 2023, 2, 28, 23)]
        [InlineData(2000, 2, 29, 2024, 2, 28, 23)]
        [InlineData(2000, 2, 29, 2024, 2, 29, 24)]
        public void CalculateAge_BirthDateAndToday_ReturnsWholeYears(int birthYear, int birthMonth, int birthDay, int year, int month, int day, int expected)
        {
            Assert.Equal(expected, CommonMethods.CalculateAge(new DateOnly(birthYear, birthMonth, birthDay), new DateOnly(year, month, day)));
        }

        [Fact]
        public void CalculateAge_OnlyBirthDate_UsesTodayUtc()
        {
            var birthday = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-30);

            Assert.Equal(30, CommonMethods.CalculateAge(birthday));
        }

        private sealed class Sample
        {
            public string Name { get; set; } = string.Empty;

            public int Count { get; set; }
        }
    }
}
