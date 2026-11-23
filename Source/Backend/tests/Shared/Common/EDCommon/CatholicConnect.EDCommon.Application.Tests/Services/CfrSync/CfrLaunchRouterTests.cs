namespace CatholicConnect.EDCommon.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrLaunchRouter"/> with a hand-written repository: when a launch is handed over to the other app, when the person stays and the current app is
    /// recorded, how a hand-over is redeemed, and that a failure never stops the sign-in.
    /// </summary>
    public class CfrLaunchRouterTests
    {
        private const string EventUrl = "https://event.example.org";
        private const string DonorUrl = "https://donor.example.org";

        /// <summary>
        /// Repository fake: answers the last app and the hand-over a test sets and records what it was given.
        /// </summary>
        private sealed class FakeLaunchRepository: ICfrLaunchRepository
        {
            /// <summary>Gets or sets the last app answered (0 = none).</summary>
            public int LastApp { get; set; }

            /// <summary>Gets or sets a value indicating whether every call throws.</summary>
            public bool Throws { get; set; }

            /// <summary>Gets or sets the token CreateTransferAsync answers (empty = none was made).</summary>
            public string Token { get; set; } = "a1b2c3";

            /// <summary>Gets or sets what RedeemTransferAsync answers (null = unknown, used or expired).</summary>
            public CfrLaunchExchangeResult? Stored { get; set; }

            /// <summary>Gets the sign-ins recorded, as the account and the app.</summary>
            public List<(int UserId, int AppId)> Recorded { get; } = [];

            /// <summary>Gets what was stored for a hand-over.</summary>
            public List<CfrLaunchExchangeResult> Created { get; } = [];

            /// <summary>Gets the hand-over tokens redeemed.</summary>
            public List<string> Redeemed { get; } = [];

            /// <summary>Returns the configured last app.</summary>
            /// <param name="userId">The account.</param>
            /// <returns>The configured last app.</returns>
            public Task<int> GetLastAppAsync(int userId)
            {
                return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LastApp);
            }

            /// <summary>Records the token and returns the configured answer.</summary>
            /// <param name="transferToken">The hand-over token.</param>
            /// <returns>The configured answer.</returns>
            public Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken)
            {
                Redeemed.Add(transferToken);
                return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Stored);
            }

            /// <summary>Records the sign-in.</summary>
            /// <param name="userId">The account.</param>
            /// <param name="appId">The app.</param>
            /// <returns>One row.</returns>
            public Task<int> RecordSignInAsync(int userId, int appId)
            {
                Recorded.Add((userId, appId));
                return Throws ? throw new InvalidOperationException("test") : Task.FromResult(1);
            }

            /// <summary>Records what was stored and returns the configured token.</summary>
            /// <param name="exchange">What CFR proved.</param>
            /// <returns>The configured token.</returns>
            public Task<string> CreateTransferAsync(CfrLaunchExchangeResult exchange)
            {
                Created.Add(exchange);
                return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Token);
            }
        }

        private readonly FakeLaunchRepository _repository = new();
        private readonly CfrLaunchExchangeResult _exchange = new() { CfrUserId = Guid.NewGuid(), Email = "user@example.org", Token = "cfr-token", ProductId = Guid.NewGuid() };

        private CfrLaunchRouter Router(bool redirectOn = true, string eventUrl = EventUrl, string donorUrl = DonorUrl)
        {
            var setting = new CfrLaunchSetting { RedirectToLastApp = redirectOn, EventAppUrl = eventUrl, DonorAppUrl = donorUrl };
            return new CfrLaunchRouter(_repository, Microsoft.Extensions.Options.Options.Create(setting), NullLogger<CfrLaunchRouter>.Instance);
        }

        [Fact]
        public async Task GetRedirectUrlAsync_LastAppIsDonorAndEventWasOpened_HandsOverToTheDonorLaunchPageAndRecordsNothing()
        {
            _repository.LastApp = (int)EDApp.Donor;

            string? url = await Router().GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Equal("https://donor.example.org/sso/authorization?transfer=a1b2c3", url);
            Assert.Same(_exchange, Assert.Single(_repository.Created));
            Assert.Empty(_repository.Recorded);
        }

        [Fact]
        public async Task GetRedirectUrlAsync_LastAppIsEventAndDonorWasOpened_HandsOverToTheEventLaunchPage()
        {
            _repository.LastApp = (int)EDApp.Event;

            string? url = await Router().GetRedirectUrlAsync(7, EDApp.Donor, _exchange);

            Assert.Equal("https://event.example.org/sso/authorization?transfer=a1b2c3", url);
        }

        [Fact]
        public async Task GetRedirectUrlAsync_AddressWithATrailingSlash_IsNormalised()
        {
            _repository.LastApp = (int)EDApp.Donor;

            string? url = await Router(donorUrl: " https://donor.example.org/ ").GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Equal("https://donor.example.org/sso/authorization?transfer=a1b2c3", url);
        }

        [Theory]
        [InlineData(0)]
        [InlineData((int)EDApp.Event)]
        public async Task GetRedirectUrlAsync_LastAppIsThisOneOrNone_StaysAndRecordsThisApp(int lastApp)
        {
            _repository.LastApp = lastApp;

            string? url = await Router().GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Null(url);
            Assert.Empty(_repository.Created);
            Assert.Equal((7, (int)EDApp.Event), Assert.Single(_repository.Recorded));
        }

        [Fact]
        public async Task GetRedirectUrlAsync_RedirectSwitchedOff_Stays()
        {
            _repository.LastApp = (int)EDApp.Donor;

            string? url = await Router(redirectOn: false).GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Null(url);
            Assert.Empty(_repository.Created);
            Assert.Equal((7, (int)EDApp.Event), Assert.Single(_repository.Recorded));
        }

        [Fact]
        public async Task GetRedirectUrlAsync_OtherAppHasNoAddress_Stays()
        {
            _repository.LastApp = (int)EDApp.Donor;

            string? url = await Router(donorUrl: string.Empty).GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Null(url);
            Assert.Empty(_repository.Created);
            Assert.Single(_repository.Recorded);
        }

        [Fact]
        public async Task GetRedirectUrlAsync_NoTransferWasMade_StaysAndRecordsThisApp()
        {
            _repository.LastApp = (int)EDApp.Donor;
            _repository.Token = string.Empty;

            string? url = await Router().GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Null(url);
            Assert.Equal((7, (int)EDApp.Event), Assert.Single(_repository.Recorded));
        }

        [Fact]
        public async Task GetRedirectUrlAsync_DatabaseThrows_StaysWithoutFailingTheSignIn()
        {
            _repository.Throws = true;

            string? url = await Router().GetRedirectUrlAsync(7, EDApp.Event, _exchange);

            Assert.Null(url);
        }

        [Fact]
        public async Task GetRedirectUrlAsync_NullExchange_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Router().GetRedirectUrlAsync(7, EDApp.Event, null!));
        }

        [Fact]
        public async Task RedeemTransferAsync_KnownToken_ReturnsWhatCfrProved()
        {
            _repository.Stored = _exchange;

            var result = await Router().RedeemTransferAsync("a1b2c3");

            Assert.Same(_exchange, result);
            Assert.Equal("a1b2c3", Assert.Single(_repository.Redeemed));
        }

        [Fact]
        public async Task RedeemTransferAsync_UnknownUsedOrExpiredToken_ReturnsNull()
        {
            Assert.Null(await Router().RedeemTransferAsync("old"));
        }

        [Fact]
        public async Task RedeemTransferAsync_DatabaseThrows_ReturnsNull()
        {
            _repository.Throws = true;

            Assert.Null(await Router().RedeemTransferAsync("a1b2c3"));
        }

        [Fact]
        public async Task RecordSignInAsync_Records_TheAccountAndTheApp()
        {
            await Router().RecordSignInAsync(7, EDApp.Donor);

            Assert.Equal((7, (int)EDApp.Donor), Assert.Single(_repository.Recorded));
        }

        [Fact]
        public async Task RecordSignInAsync_DatabaseThrows_DoesNotThrow()
        {
            _repository.Throws = true;

            await Router().RecordSignInAsync(7, EDApp.Donor);

            Assert.Single(_repository.Recorded);
        }

        [Fact]
        public async Task GetHandOverUrlAsync_DonorOpened_HandsOverToTheEventLaunchPageWhateverTheLastApp()
        {
            _repository.LastApp = (int)EDApp.Donor;

            string? url = await Router().GetHandOverUrlAsync(EDApp.Donor, _exchange);

            Assert.Equal("https://event.example.org/sso/authorization?transfer=a1b2c3", url);
            Assert.Same(_exchange, Assert.Single(_repository.Created));
            Assert.Empty(_repository.Recorded);
        }

        [Fact]
        public async Task GetHandOverUrlAsync_EventOpened_HandsOverToTheDonorLaunchPage()
        {
            string? url = await Router().GetHandOverUrlAsync(EDApp.Event, _exchange);

            Assert.Equal("https://donor.example.org/sso/authorization?transfer=a1b2c3", url);
        }

        [Fact]
        public async Task GetHandOverUrlAsync_RedirectSwitchedOffOrNoAddress_ReturnsNull()
        {
            Assert.Null(await Router(redirectOn: false).GetHandOverUrlAsync(EDApp.Donor, _exchange));
            Assert.Null(await Router(eventUrl: string.Empty).GetHandOverUrlAsync(EDApp.Donor, _exchange));
            Assert.Empty(_repository.Created);
        }

        [Fact]
        public async Task GetHandOverUrlAsync_DatabaseThrows_ReturnsNull()
        {
            _repository.Throws = true;

            Assert.Null(await Router().GetHandOverUrlAsync(EDApp.Donor, _exchange));
        }

        [Fact]
        public async Task GetHandOverUrlAsync_NullExchange_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Router().GetHandOverUrlAsync(EDApp.Donor, null!));
        }
    }
}
