namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIDataTool
{
    /// <summary>
    /// Tests for <see cref="AIDataToolCatalog"/>: the tools of each portal, that every tool is a known read-only procedure, the rights that open each tool and that nothing in the registry names a class of data that must never reach the model.
    /// </summary>
    public class AIDataToolCatalogTests
    {
        /// <summary>The Diocese portal has exactly the six curated tools.</summary>
        [Fact]
        public void ForPortal_Diocese_ListsTheSixTools()
        {
            var codes = AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal).Select(tool => tool.Code);

            Assert.Equal(["GetBishopMessage", "GetDioceseOverview", "GetRecentAnnouncements", "GetBirthdays", "FindParish", "GetUpcomingEvents"], codes);
        }

        /// <summary>The Parish portal has exactly the nine curated tools.</summary>
        [Fact]
        public void ForPortal_Parish_ListsTheNineTools()
        {
            var codes = AIDataToolCatalog.ForPortal(AIChatLimits.ParishPortal).Select(tool => tool.Code);

            Assert.Equal(["GetPastorMessage", "GetParishOverview", "GetMemberBirthdays", "GetRecentAnnouncements", "GetUpcomingEvents", "GetMassSchedule", "GetStaffList", "GetFamilyStatistics", "GetMemberStatistics"], codes);
        }

        /// <summary>A parish tool is never in the Diocese list and a diocese tool is never in the Parish list (portal isolation).</summary>
        [Fact]
        public void ForPortal_NeverMixesThePortals()
        {
            Assert.All(AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal), tool => Assert.Equal(AIChatLimits.DiocesePortal, tool.Portal));
            Assert.All(AIDataToolCatalog.ForPortal(AIChatLimits.ParishPortal), tool => Assert.Equal(AIChatLimits.ParishPortal, tool.Portal));
            Assert.DoesNotContain(AIDataToolCatalog.ForPortal(AIChatLimits.DiocesePortal), tool => tool.Code is "GetPastorMessage" or "GetMemberBirthdays" or "GetMassSchedule" or "GetStaffList");
            Assert.DoesNotContain(AIDataToolCatalog.ForPortal(AIChatLimits.ParishPortal), tool => tool.Code is "GetBishopMessage" or "FindParish" or "GetBirthdays" or "GetDioceseOverview");
        }

        /// <summary>An unknown, empty or other portal has no tool.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("event")]
        [InlineData("DIOCESE")]
        public void ForPortal_UnknownPortal_IsEmpty(string? portal)
        {
            Assert.Empty(AIDataToolCatalog.ForPortal(portal));
            Assert.Empty(AIDataToolCatalog.FeatureIdsFor(portal));
            Assert.Empty(AIDataToolCatalog.Offered(portal, [1, 5, 6, 10, 14, 57, 60, 91]));
        }

        /// <summary>Every tool code is plain letters (it goes into the audit row and the prompt) and unique within its portal.</summary>
        [Fact]
        public void All_CodesArePlainLettersAndUniquePerPortal()
        {
            Assert.All(AIDataToolCatalog.All, tool => Assert.Matches("^[A-Za-z]+$", tool.Code));
            Assert.Equal(AIDataToolCatalog.All.Count, AIDataToolCatalog.All.Select(tool => (tool.Portal, tool.Code)).Distinct().Count());
        }

        /// <summary>Every tool runs a procedure that the repository accepts, and every accepted procedure has a tool: nothing can run that is not in the registry.</summary>
        [Fact]
        public void All_ProceduresAreExactlyTheRepositoryWhitelist()
        {
            Assert.Equal(StoredProcedure.DataToolProcedures.Order(), AIDataToolCatalog.All.Select(tool => tool.Procedure).Order());
            Assert.Equal(AIDataToolCatalog.All.Count, AIDataToolCatalog.All.Select(tool => tool.Procedure).Distinct().Count());
        }

        /// <summary>Every tool has a one-line English description and at least one feature that opens it.</summary>
        [Fact]
        public void All_HaveADescriptionAndAFeature()
        {
            Assert.All(AIDataToolCatalog.All, tool =>
            {
                Assert.False(string.IsNullOrWhiteSpace(tool.Description));
                Assert.DoesNotContain('\n', tool.Description);
                Assert.True(tool.Description.Length <= 300);
                Assert.NotEmpty(tool.FeatureIds);
                Assert.All(tool.FeatureIds, id => Assert.True(id > 0));
            });
        }

        /// <summary>A default period is one the router accepts, and only a tool with a period has one.</summary>
        [Fact]
        public void All_DefaultPeriodsAreKnown()
        {
            Assert.All(AIDataToolCatalog.All.Where(tool => tool.DefaultPeriod is not null), tool => Assert.Contains(tool.DefaultPeriod, AIDataToolRequestLimits.Periods));
        }

        /// <summary>The registry names no class of data the design withholds: sacramental records, donors, children, ID numbers, passwords, tokens.</summary>
        [Fact]
        public void All_NamesNoWithheldClassOfData()
        {
            string[] withheld = ["Sacrament", "Baptism", "Confirmation", "Eucharist", "Matrimony", "Funeral", "Donor", "Donation", "Giving", "Password", "Token", "Child", "Minor", "Student", "Ssn", "Secret"];
            Assert.All(AIDataToolCatalog.All, tool => Assert.DoesNotContain(withheld, word => tool.Code.Contains(word, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>The feature ids of a portal are the sorted distinct union of the features of its tools.</summary>
        [Fact]
        public void FeatureIdsFor_IsTheSortedDistinctUnion()
        {
            Assert.Equal([1, 5, 6, 10, 14, 15, 16, 17, 43, 60], AIDataToolCatalog.FeatureIdsFor(AIChatLimits.DiocesePortal));
            Assert.Equal([1, 7, 21, 57, 72, 73, 74, 91, 115], AIDataToolCatalog.FeatureIdsFor(AIChatLimits.ParishPortal));
        }

        /// <summary>The two statistics tools follow the right of their own page: Family Statistics (73) and Member Statistics (74), each alone.</summary>
        [Fact]
        public void Offered_StatisticsFeatures_OfferOnlyTheirOwnTool()
        {
            Assert.Equal(["GetFamilyStatistics"], AIDataToolCatalog.Offered(AIChatLimits.ParishPortal, [73]).Select(tool => tool.Code));
            Assert.Equal(["GetMemberStatistics"], AIDataToolCatalog.Offered(AIChatLimits.ParishPortal, [74]).Select(tool => tool.Code));
            Assert.Empty(AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [73, 74]));
        }

        /// <summary>A role with no readable feature gets no tool.</summary>
        [Fact]
        public void Offered_NoReadableFeature_NoTool()
        {
            Assert.Empty(AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, []));
            Assert.Empty(AIDataToolCatalog.Offered(AIChatLimits.ParishPortal, [999]));
        }

        /// <summary>A tool is offered when ANY of its features is readable, and only then.</summary>
        [Fact]
        public void Offered_AnyOneOfTheFeaturesOpensTheTool()
        {
            var onlyBirthdayPage = AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [17]).Select(tool => tool.Code);
            var dashboard = AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [1]).Select(tool => tool.Code);
            var bishopPage = AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [6]).Select(tool => tool.Code);
            var clusterOnly = AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [11]).Select(tool => tool.Code); // 11 is the Cluster page since the merge of dev: it opens no data tool

            Assert.Equal(["GetBirthdays"], onlyBirthdayPage);
            Assert.Equal(["GetBishopMessage", "GetDioceseOverview"], dashboard);
            Assert.Equal(["GetBishopMessage"], bishopPage);
            Assert.Empty(clusterOnly);
        }

        /// <summary>The Parish member role (Dashboard and Announcements only) is offered the overview and the announcements, never staff, birthdays or the Mass schedule.</summary>
        [Fact]
        public void Offered_ParishMemberRole_GetsOnlyWhatItsPagesShow()
        {
            var codes = AIDataToolCatalog.Offered(AIChatLimits.ParishPortal, [1, 21]).Select(tool => tool.Code);

            Assert.Equal(["GetParishOverview", "GetRecentAnnouncements"], codes);
        }

        /// <summary>A readable feature of the OTHER portal's number space does not open a tool of this portal by itself: the ids are looked up per portal.</summary>
        [Fact]
        public void Offered_UsesThePortalOwnFeatureIds()
        {
            // 115 is the Parish Events page; the Diocese Events page is 60
            Assert.Empty(AIDataToolCatalog.Offered(AIChatLimits.DiocesePortal, [115, 91, 72, 57, 21, 7]));
            Assert.Empty(AIDataToolCatalog.Offered(AIChatLimits.ParishPortal, [60, 43, 17, 16, 15, 14, 11, 10, 6, 5]));
        }
    }
}
