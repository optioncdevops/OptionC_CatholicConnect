namespace CatholicConnect.AIAssistant.Application.Services.AIDataTool
{
    /// <summary>
    /// The portal page features whose Read right opens a data tool. The numbers are the menu feature ids of the Diocese portal (<c>DioceseFeature</c>) and of the Parish portal (<c>ParishFeature</c>): the same pages show the
    /// same data, and a role that cannot read the page gets no tool. This service never references another service's project, so the ids are repeated here and checked by a test against the scripts' lists.
    /// </summary>
    public static class AIDataToolFeatureIds
    {
        /// <summary>The Diocese portal features.</summary>
        public static class Diocese
        {
            /// <summary>The Dashboard.</summary>
            public const int Dashboard = 1;

            /// <summary>The announcements.</summary>
            public const int Announcements = 5;

            /// <summary>The Bishop's message.</summary>
            public const int BishopMessage = 6;

            /// <summary>The Parish list.</summary>
            public const int Parish = 10;

            /// <summary>The Pastors page.</summary>
            public const int Pastors = 14;

            /// <summary>The Religious Men page.</summary>
            public const int ReligiousMen = 15;

            /// <summary>The Religious Women page.</summary>
            public const int ReligiousWomen = 16;

            /// <summary>The Staff page.</summary>
            public const int Staff = 17;

            /// <summary>The Seminarians page.</summary>
            public const int Seminarians = 43;

            /// <summary>The Events page.</summary>
            public const int Events = 60;
        }

        /// <summary>The Parish portal features.</summary>
        public static class Parish
        {
            /// <summary>The Dashboard.</summary>
            public const int Dashboard = 1;

            /// <summary>The Staff page.</summary>
            public const int Staff = 7;

            /// <summary>The announcements.</summary>
            public const int Announcements = 21;

            /// <summary>The Mass Schedule page.</summary>
            public const int MassSchedule = 57;

            /// <summary>The Birthday Report.</summary>
            public const int BirthdayReport = 72;

            /// <summary>The Pastor Message page.</summary>
            public const int PastorMessage = 91;

            /// <summary>The Family Statistics page.</summary>
            public const int FamilyStatistics = 73;

            /// <summary>The Member Statistics page.</summary>
            public const int MemberStatistics = 74;

            /// <summary>The Events page.</summary>
            public const int Events = 115;
        }
    }

    /// <summary>
    /// The code registry of the data tools of the portal chat: every tool the model can ask for, per portal, with the page rights that open it and the arguments it takes. A tool exists only here (nothing is read from
    /// the model or the database to extend the list) and every tool is a stored procedure that only reads (scripts 076 and 077).
    /// </summary>
    public static class AIDataToolCatalog
    {
        /// <summary>
        /// Every tool of both portals.
        /// </summary>
        public static IReadOnlyList<AIDataToolDefinition> All { get; } =
        [
            new() { Code = "GetBishopMessage", Portal = AIChatLimits.DiocesePortal, PageRoute = "/", Description = "The current message of the Bishop, as the Dashboard shows it.", Procedure = StoredProcedure.DataToolDioceseGetBishopMessage, FeatureIds = [AIDataToolFeatureIds.Diocese.Dashboard, AIDataToolFeatureIds.Diocese.BishopMessage] },
            new() { Code = "GetDioceseOverview", Portal = AIChatLimits.DiocesePortal, PageRoute = "/", Description = "The counts of the Dashboard cards of the diocese: parishes, mission parishes, vicariates, pastors, staff, religious men and women, seminarians, institutes, ministries, programs, families and members.", Procedure = StoredProcedure.DataToolDioceseGetDioceseOverview, FeatureIds = [AIDataToolFeatureIds.Diocese.Dashboard] },
            new() { Code = "GetRecentAnnouncements", Portal = AIChatLimits.DiocesePortal, PageRoute = "/announcements", Description = "The current announcements this user may see (title, text and dates), newest first.", Procedure = StoredProcedure.DataToolDioceseGetRecentAnnouncements, FeatureIds = [AIDataToolFeatureIds.Diocese.Announcements], AcceptsLimit = true },
            new() { Code = "GetBirthdays", Portal = AIChatLimits.DiocesePortal, Description = "Birthdays of the clergy, the diocese staff and the religious men, women and seminarians in a period; adults are named, anyone else is only counted; month and day only.", Procedure = StoredProcedure.DataToolDioceseGetBirthdays, FeatureIds = [AIDataToolFeatureIds.Diocese.Pastors, AIDataToolFeatureIds.Diocese.ReligiousMen, AIDataToolFeatureIds.Diocese.ReligiousWomen, AIDataToolFeatureIds.Diocese.Staff, AIDataToolFeatureIds.Diocese.Seminarians], DefaultPeriod = AIDataToolRequestLimits.PeriodMonth, AcceptsLimit = true },
            new() { Code = "FindParish", Portal = AIChatLimits.DiocesePortal, PageRoute = "/parishes", Description = "Finds parishes of this diocese by the start of a name or of a word of it: city, pastor and parish office phone.", Procedure = StoredProcedure.DataToolDioceseFindParish, FeatureIds = [AIDataToolFeatureIds.Diocese.Parish], Search = AIDataToolSearchMode.Required, AcceptsLimit = true },
            new() { Code = "GetUpcomingEvents", Portal = AIChatLimits.DiocesePortal, PageRoute = "/events", Description = "Published diocese events that fall in a period: title, time, venue and dates.", Procedure = StoredProcedure.DataToolDioceseGetUpcomingEvents, FeatureIds = [AIDataToolFeatureIds.Diocese.Events], DefaultPeriod = AIDataToolRequestLimits.PeriodNext30, AcceptsLimit = true },
            new() { Code = "GetPastorMessage", Portal = AIChatLimits.ParishPortal, PageRoute = "/pastor-message", Description = "The current message of the pastor of this parish.", Procedure = StoredProcedure.DataToolParishGetPastorMessage, FeatureIds = [AIDataToolFeatureIds.Parish.PastorMessage] },
            new() { Code = "GetParishOverview", Portal = AIChatLimits.ParishPortal, PageRoute = "/", Description = "The figures of the Dashboard of this parish that the user may read: mission parishes, families, members, councils, associations, communities and institutions.", Procedure = StoredProcedure.DataToolParishGetParishOverview, FeatureIds = [AIDataToolFeatureIds.Parish.Dashboard] },
            new() { Code = "GetMemberBirthdays", Portal = AIChatLimits.ParishPortal, PageRoute = "/birthday-report", Description = "Birthdays of the active members of this parish in a period; adults are named, anyone else is only counted; month and day only.", Procedure = StoredProcedure.DataToolParishGetMemberBirthdays, FeatureIds = [AIDataToolFeatureIds.Parish.BirthdayReport], DefaultPeriod = AIDataToolRequestLimits.PeriodMonth, AcceptsLimit = true },
            new() { Code = "GetRecentAnnouncements", Portal = AIChatLimits.ParishPortal, PageRoute = "/announcements", Description = "The current announcements this user may see, of the parish and of the diocese (title, text and dates), newest first.", Procedure = StoredProcedure.DataToolParishGetRecentAnnouncements, FeatureIds = [AIDataToolFeatureIds.Parish.Announcements], AcceptsLimit = true },
            new() { Code = "GetUpcomingEvents", Portal = AIChatLimits.ParishPortal, PageRoute = "/events", Description = "Published events of the parish and of the diocese for this parish that fall in a period: title, time, venue and dates.", Procedure = StoredProcedure.DataToolParishGetUpcomingEvents, FeatureIds = [AIDataToolFeatureIds.Parish.Events], DefaultPeriod = AIDataToolRequestLimits.PeriodNext30, AcceptsLimit = true },
            new() { Code = "GetMassSchedule", Portal = AIChatLimits.ParishPortal, PageRoute = "/mass-schedule", Description = "The Mass schedule of this parish and its mission parishes: type, days, times, place and language.", Procedure = StoredProcedure.DataToolParishGetMassSchedule, FeatureIds = [AIDataToolFeatureIds.Parish.MassSchedule], AcceptsLimit = true },
            new() { Code = "GetStaffList", Portal = AIChatLimits.ParishPortal, PageRoute = "/staff", Description = "The staff of this parish by name and role; names and roles only; an optional search by the start of a first or last name.", Procedure = StoredProcedure.DataToolParishGetStaffList, FeatureIds = [AIDataToolFeatureIds.Parish.Staff], Search = AIDataToolSearchMode.Optional, AcceptsLimit = true },
            new() { Code = "GetFamilyStatistics", Portal = AIChatLimits.ParishPortal, PageRoute = "/family-statistics", Description = "The family figures of this parish for this year: active and inactive families now, new families this year and in the last 30 days, families made inactive, transferred out or deleted this year (counts only).", Procedure = StoredProcedure.DataToolParishGetFamilyStatistics, FeatureIds = [AIDataToolFeatureIds.Parish.FamilyStatistics] },
            new() { Code = "GetMemberStatistics", Portal = AIChatLimits.ParishPortal, PageRoute = "/member-statistics", Description = "The member figures of this parish: members in total, active and inactive, men and women, children under 18, adults and seniors, new members this year and in the last 30 days (counts only, no names).", Procedure = StoredProcedure.DataToolParishGetMemberStatistics, FeatureIds = [AIDataToolFeatureIds.Parish.MemberStatistics] },
        ];

        /// <summary>
        /// Returns the tools of one portal.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <returns>The tools of the portal; empty for any other value.</returns>
        public static IReadOnlyList<AIDataToolDefinition> ForPortal(string? portal)
        {
            return [.. All.Where(tool => string.Equals(tool.Portal, portal, StringComparison.Ordinal))];
        }

        /// <summary>
        /// Returns the distinct features whose Read right opens at least one tool of a portal, in ascending order.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <returns>The feature ids; empty for an unknown portal.</returns>
        public static IReadOnlyList<int> FeatureIdsFor(string? portal)
        {
            return [.. ForPortal(portal).SelectMany(tool => tool.FeatureIds).Distinct().Order()];
        }

        /// <summary>
        /// Keeps the tools that at least one of the readable features opens.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <param name="readableFeatureIds">The features on which the user's role holds a Read right.</param>
        /// <returns>The tools of the portal the role may use; empty when none.</returns>
        public static IReadOnlyList<AIDataToolDefinition> Offered(string? portal, IReadOnlyCollection<int> readableFeatureIds)
        {
            ArgumentNullException.ThrowIfNull(readableFeatureIds);
            return [.. ForPortal(portal).Where(tool => tool.FeatureIds.Any(readableFeatureIds.Contains))];
        }

        /// <summary>
        /// Returns the portal pages that show the data of the tools that ran, so the answer can offer the menu path and a button to check the data there.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <param name="runs">The tool runs of the message; only the successful ones count.</param>
        /// <returns>The routes, distinct, in the order of the runs; empty when no run succeeded or its tool has no page.</returns>
        public static IReadOnlyList<string> GetPageRoutes(string? portal, IEnumerable<AIDataToolRunRecord> runs)
        {
            ArgumentNullException.ThrowIfNull(runs);
            var tools = ForPortal(portal);
            return [.. runs.Where(run => run.Status == AIDataToolRunStatus.Success).Select(run => tools.FirstOrDefault(tool => tool.Code == run.ToolCode)?.PageRoute).OfType<string>().Distinct(StringComparer.Ordinal)];
        }
    }
}
