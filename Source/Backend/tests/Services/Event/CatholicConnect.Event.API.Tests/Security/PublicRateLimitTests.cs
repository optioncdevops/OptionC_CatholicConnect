using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="PublicRateLimit"/> (security review M2): the client address a call is counted under, the permit limits from the settings, the 429
    /// registration, and the policy each anonymous or credential endpoint carries.
    /// </summary>
    public class PublicRateLimitTests
    {
        private static IConfiguration Settings(params (string Key, string Value)[] pairs)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(pairs.ToDictionary(p => p.Key, p => (string?)p.Value)).Build();
        }

        [Fact]
        public void ClientKey_UsesTheFirstForwardedAddress()
        {
            var context = new DefaultHttpContext();
            context.Request.Headers[PublicRateLimit.ForwardedForHeader] = "203.0.113.7, 10.0.0.2";

            Assert.Equal("203.0.113.7", PublicRateLimit.ClientKey(context));
        }

        [Fact]
        public void ClientKey_FallsBackToTheRemoteAddressThenUnknown()
        {
            var context = new DefaultHttpContext();
            Assert.Equal(PublicRateLimit.UnknownClient, PublicRateLimit.ClientKey(context));

            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("198.51.100.4");
            Assert.Equal("198.51.100.4", PublicRateLimit.ClientKey(context));
        }

        [Fact]
        public void ClientKey_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => PublicRateLimit.ClientKey(null!));
        }

        [Theory]
        [InlineData(null, 20)]
        [InlineData("", 20)]
        [InlineData("abc", 20)]
        [InlineData("0", 20)]
        [InlineData("-5", 20)]
        [InlineData("7", 7)]
        public void PermitLimit_ReadsAPositiveNumberElseTheDefault(string? value, int expected)
        {
            var configuration = value is null ? Settings() : Settings((PublicRateLimit.CredentialSettingName, value));

            Assert.Equal(expected, PublicRateLimit.PermitLimit(configuration, PublicRateLimit.CredentialSettingName, 20));
        }

        [Fact]
        public void Defaults_AreTwentyCredentialCallsAndThreeHundredPublicReadsAMinute()
        {
            Assert.Equal(20, PublicRateLimit.DefaultCredentialPermitLimit);
            Assert.Equal(300, PublicRateLimit.DefaultPublicPermitLimit);
            Assert.Equal(60, PublicRateLimit.WindowSeconds);
        }

        [Fact]
        public void SignUpLimit_IsFiveAMinuteByDefaultAndReadsItsOwnSetting()
        {
            Assert.Equal(5, PublicRateLimit.DefaultSignUpPermitLimit);
            Assert.Equal(5, PublicRateLimit.PermitLimit(Settings(), PublicRateLimit.SignUpSettingName, PublicRateLimit.DefaultSignUpPermitLimit));
            Assert.Equal(9, PublicRateLimit.PermitLimit(Settings((PublicRateLimit.SignUpSettingName, "9")), PublicRateLimit.SignUpSettingName, PublicRateLimit.DefaultSignUpPermitLimit));
        }

        [Fact]
        public void SignUpWindow_RefusesTheSixthSignUpOfOneAddressInAMinute()
        {
            using var limiter = PublicRateLimit.Window("client", PublicRateLimit.DefaultSignUpPermitLimit).Factory("client");

            for (int call = 0; call < PublicRateLimit.DefaultSignUpPermitLimit; call++)
            {
                Assert.True(limiter.AttemptAcquire().IsAcquired);
            }

            Assert.False(limiter.AttemptAcquire().IsAcquired);
        }

        [Fact]
        public void AddPublicRateLimit_RegistersTheLimiterOptions()
        {
            var services = new ServiceCollection();

            services.AddPublicRateLimit(Settings());

            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;
            Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
            Assert.NotNull(options.OnRejected);
        }

        [Fact]
        public void Window_RefusesTheCallAfterThePermitLimit()
        {
            var partition = PublicRateLimit.Window("client", 2);
            using var limiter = partition.Factory("client");

            Assert.True(limiter.AttemptAcquire().IsAcquired);
            Assert.True(limiter.AttemptAcquire().IsAcquired);
            Assert.False(limiter.AttemptAcquire().IsAcquired);
        }

        [Theory]
        [InlineData(typeof(PublicEventController), null, PublicRateLimit.PublicPolicy)]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.SignIn), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.ForgotPassword), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.ResetPassword), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignUp), PublicRateLimit.SignUpPolicy)]
        [InlineData(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SignIn), PublicRateLimit.CredentialsPolicy)]
        [InlineData(typeof(ParticipantAccountController), nameof(ParticipantAccountController.SendVerificationCode), PublicRateLimit.CredentialsPolicy)]
        public void TheAnonymousAndCredentialEndpoints_CarryTheirPolicy(Type controller, string? action, string policy)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var attribute = action is null
                ? controller.GetCustomAttribute<EnableRateLimitingAttribute>()
                : controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttribute<EnableRateLimitingAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(policy, attribute!.PolicyName);
        }
    }
}
