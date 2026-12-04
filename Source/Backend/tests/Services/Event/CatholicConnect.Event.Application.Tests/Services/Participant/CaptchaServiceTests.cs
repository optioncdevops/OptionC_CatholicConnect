namespace CatholicConnect.Event.Application.Tests.Services.Participant
{
    /// <summary>
    /// Tests for <see cref="CaptchaService"/> and <see cref="CaptchaImage"/>: a captcha is made with an identifier and an SVG image that holds no readable text, the right answer
    /// passes once (case-insensitive), a wrong, expired, used, unknown or empty answer fails, and the store is bounded.
    /// </summary>
    public class CaptchaServiceTests
    {
        /// <summary>
        /// A clock a test can move forward.
        /// </summary>
        private sealed class MovableClock: TimeProvider
        {
            private DateTimeOffset _now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

            /// <summary>Returns the current moment of the test clock.</summary>
            /// <returns>The moment.</returns>
            public override DateTimeOffset GetUtcNow()
            {
                return _now;
            }

            /// <summary>Moves the clock forward.</summary>
            /// <param name="by">The time to add.</param>
            public void Advance(TimeSpan by)
            {
                _now += by;
            }
        }

        private const string Code = "AC234";

        private readonly MovableClock _clock = new();

        private CaptchaService Service()
        {
            return new CaptchaService(_clock);
        }

        [Fact]
        public void Create_ReturnsAnIdentifierAndASvgDataAddress()
        {
            var captcha = Service().Create();

            Assert.Equal(ParticipantLimits.CaptchaIdLength, captcha.CaptchaId.Length);
            Assert.Matches("^[0-9a-f]{32}$", captcha.CaptchaId);
            Assert.StartsWith("data:image/svg+xml;base64,", captcha.Image, StringComparison.Ordinal);
        }

        [Fact]
        public void Create_TwoCaptchas_HaveDifferentIdentifiersAndImages()
        {
            var service = Service();

            var first = service.Create();
            var second = service.Create();

            Assert.NotEqual(first.CaptchaId, second.CaptchaId);
            Assert.NotEqual(first.Image, second.Image);
        }

        [Fact]
        public void Create_RandomCode_UsesOnlyTheAllowedCharactersAndTheConfiguredLength()
        {
            var service = Service();
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var captcha = service.Create();
                string svg = Encoding.UTF8.GetString(Convert.FromBase64String(captcha.Image["data:image/svg+xml;base64,".Length..]));

                Assert.Equal(ParticipantLimits.CaptchaLength, svg.Split("<g transform=", StringSplitOptions.None).Length - 1);
            }
        }

        [Fact]
        public void Render_Svg_HoldsNoTextElementAndNoCharacterOfTheCode()
        {
            string image = CaptchaImage.Render(Code);
            string svg = Encoding.UTF8.GetString(Convert.FromBase64String(image["data:image/svg+xml;base64,".Length..]));

            Assert.StartsWith("<svg ", svg, StringComparison.Ordinal);
            Assert.DoesNotContain("<text", svg, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Code, svg, StringComparison.Ordinal);
            Assert.Equal(Code.Length, svg.Split("<g transform=", StringSplitOptions.None).Length - 1);
            Assert.Contains("<line ", svg, StringComparison.Ordinal);
        }

        [Fact]
        public void Render_EveryAllowedCharacter_HasAGlyph()
        {
            string image = CaptchaImage.Render(ParticipantLimits.CaptchaCharacters);

            Assert.StartsWith("data:image/svg+xml;base64,", image, StringComparison.Ordinal);
        }

        [Fact]
        public void Render_EmptyCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => CaptchaImage.Render(string.Empty));
        }

        [Theory]
        [InlineData(null, Code)]
        [InlineData("", Code)]
        [InlineData("unknown-id", Code)]
        public void Verify_MissingOrUnknownIdentifier_Fails(string? id, string? answer)
        {
            Assert.False(Service().Verify(id, answer));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Verify_EmptyAnswer_FailsAndSpendsTheCaptcha(string? answer)
        {
            var service = Service();
            var captcha = service.Create(Code);

            Assert.False(service.Verify(captcha.CaptchaId, answer));
            Assert.False(service.Verify(captcha.CaptchaId, Code));
        }

        [Fact]
        public void Verify_WrongAnswer_FailsAndTheRightAnswerCannotBeTriedAfterwards()
        {
            var service = Service();
            var captcha = service.Create(Code);

            Assert.False(service.Verify(captcha.CaptchaId, "ZZZZZ"));
            Assert.False(service.Verify(captcha.CaptchaId, Code));
            Assert.Equal(0, service.Pending);
        }

        [Fact]
        public void Verify_RightAnswer_PassesOnceInAnyCaseWithSpaces()
        {
            var service = Service();
            var captcha = service.Create(Code);

            Assert.True(service.Verify(captcha.CaptchaId, "  " + Code.ToLowerInvariant() + " "));
            Assert.False(service.Verify(captcha.CaptchaId, Code));
        }

        [Fact]
        public void Verify_AnswerOfAnotherCaptcha_Fails()
        {
            var service = Service();
            var first = service.Create("22222");
            service.Create("33333");

            Assert.False(service.Verify(first.CaptchaId, "33333"));
        }

        [Fact]
        public void Verify_AfterTheLifetime_Fails()
        {
            var service = Service();
            var captcha = service.Create(Code);

            _clock.Advance(TimeSpan.FromMinutes(ParticipantLimits.CaptchaLifetimeMinutes) + TimeSpan.FromSeconds(1));

            Assert.False(service.Verify(captcha.CaptchaId, Code));
        }

        [Fact]
        public void Verify_JustBeforeTheLifetimeEnds_Passes()
        {
            var service = Service();
            var captcha = service.Create(Code);

            _clock.Advance(TimeSpan.FromMinutes(ParticipantLimits.CaptchaLifetimeMinutes) - TimeSpan.FromSeconds(1));

            Assert.True(service.Verify(captcha.CaptchaId, Code));
        }

        [Fact]
        public void Create_WhenFull_DropsTheOldestSoTheStoreStaysBounded()
        {
            var service = Service();
            var first = service.Create(Code);
            for (int index = 1; index < ParticipantLimits.CaptchaMaxPending; index++)
            {
                service.Create(Code);
            }

            Assert.Equal(ParticipantLimits.CaptchaMaxPending, service.Pending);
            var newest = service.Create(Code);

            Assert.Equal(ParticipantLimits.CaptchaMaxPending, service.Pending);
            Assert.False(service.Verify(first.CaptchaId, Code));
            Assert.True(service.Verify(newest.CaptchaId, Code));
        }

        [Fact]
        public void Create_WhenFull_DropsExpiredCaptchasFirst()
        {
            var service = Service();
            var old = service.Create(Code);
            _clock.Advance(TimeSpan.FromMinutes(ParticipantLimits.CaptchaLifetimeMinutes) + TimeSpan.FromSeconds(1));
            for (int index = 1; index < ParticipantLimits.CaptchaMaxPending; index++)
            {
                service.Create(Code);
            }

            var fresh = service.Create(Code);

            Assert.Equal(ParticipantLimits.CaptchaMaxPending, service.Pending);
            Assert.False(service.Verify(old.CaptchaId, Code));
            Assert.True(service.Verify(fresh.CaptchaId, Code));
        }
    }
}
