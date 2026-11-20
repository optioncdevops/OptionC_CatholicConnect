namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParish360Repository: answers with the configured 360 View and counts its calls.
    /// </summary>
    public sealed class FakeParish360Repository: IParish360Repository
    {
        /// <summary>Gets or sets the 360 View answered by GetAsync, or null when the parish is gone. By default every section is filled and readable.</summary>
        public Parish360Result? View { get; set; } = new()
        {
            Parish = new DashboardParishResult { ParishName = "Saint Mary", Patron = "Saint Mary", StartedOn = new DateTime(1950, 1, 1), EstablishedOn = new DateTime(1955, 1, 1) },
            Access = new Parish360AccessResult
            {
                CanReadClergy = true,
                CanReadClusters = true,
                CanReadActivities = true,
                CanReadBaptisms = true,
                CanReadEucharists = true,
                CanReadConfirmations = true,
                CanReadMatrimonies = true,
                CanReadAnointings = true,
                CanReadFunerals = true
            },
            Counts = new Parish360CountResult { MissionParishes = 1, Families = 12, Members = 40, Councils = 2, Associations = 3, Communities = 1, BaseCommunities = 4, Programs = 2, Institutions = 1 },
            Clergy = [new ParishClergyResult { UserId = 3, Name = "Peter Pastor", Email = "pastor@test.local", RoleId = 6, RoleName = "Pastor" }],
            Clusters = [new MissionParishLinkResult { Id = 30, Code = "M1", Name = "Saint Mission", Patron = "Saint Mission", City = "Town" }],
            RecentSacraments =
            [
                new Parish360SacramentResult { FeatureId = 9, Id = 1, Name = "Ann Alpha", SacramentDate = new DateTime(2024, 4, 1) },
                new Parish360SacramentResult { FeatureId = 10, Id = 2, Name = "Bob Beta", SacramentDate = new DateTime(2024, 5, 1) },
                new Parish360SacramentResult { FeatureId = 11, Id = 3, Name = "Cy Gamma", SacramentDate = new DateTime(2024, 6, 1) },
                new Parish360SacramentResult { FeatureId = 12, Id = 4, Name = "Gus Groom & Bea Bride", SacramentDate = new DateTime(2024, 7, 1) },
                new Parish360SacramentResult { FeatureId = 14, Id = 5, Name = "Di Delta", SacramentDate = new DateTime(2024, 8, 1) },
                new Parish360SacramentResult { FeatureId = 15, Id = 6, Name = "Ed Early", SacramentDate = new DateTime(2024, 9, 1) }
            ],
            UpcomingActivities = [new ActivityCalendarResult { Id = 8, Title = "Feast Day", StartsAt = new DateTime(2030, 1, 1, 9, 0, 0), ParentKind = 0, ParentName = "Saint Mary" }]
        };

        /// <summary>Gets or sets a value indicating whether the call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured 360 View.</summary>
        /// <returns>The configured 360 View.</returns>
        public Task<Parish360Result?> GetAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(View);
        }
    }
}
