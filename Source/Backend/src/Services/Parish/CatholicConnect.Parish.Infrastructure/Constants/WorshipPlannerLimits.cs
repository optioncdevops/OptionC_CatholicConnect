namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the worship planner (the columns of script 091 and the legacy forms): the services and templates, the schedule items, the rehearsals, the
    /// teams and the worship roles, and the sort columns of the two lists. The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class WorshipPlannerLimits
    {
        /// <summary>The longest service title (Parish.WorshipService.Title, nvarchar(50)).</summary>
        public const int ServiceTitleMaxLength = 50;

        /// <summary>The longest place of a service (nvarchar(50)).</summary>
        public const int PlaceMaxLength = 50;

        /// <summary>The longest schedule memo accepted (the column is nvarchar(max); the request is bounded).</summary>
        public const int ScheduleMemoMaxLength = 20000;

        /// <summary>The parameter size of an nvarchar(max) column (ADO.NET's -1).</summary>
        public const int UnboundedTextSize = -1;

        /// <summary>The longest title of a schedule item or a rehearsal (nvarchar(100)).</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest duration of a schedule item (free text, nvarchar(50)).</summary>
        public const int DurationMaxLength = 50;

        /// <summary>The longest Led By of a schedule item (nvarchar(100)).</summary>
        public const int LedByMaxLength = 100;

        /// <summary>The lowest order number of a schedule item.</summary>
        public const int OrderNoMin = 1;

        /// <summary>The highest order number of a schedule item (smallint, CK_WorshipServiceItem_OrderNo).</summary>
        public const int OrderNoMax = 999;

        /// <summary>The first status of a schedule item or a rehearsal (Active or Not Started).</summary>
        public const byte FirstStatus = 1;

        /// <summary>The last status of a schedule item or a rehearsal (Cancelled).</summary>
        public const byte LastStatus = 4;

        /// <summary>The most songs one schedule item may have.</summary>
        public const int SongsMax = 20;

        /// <summary>The longest description of a rehearsal or a team (nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The most office periods a parish may have (three per week day, Parish.ParishOfficeTiming, script 887).</summary>
        public const int OfficeTimingsMax = 21;

        /// <summary>The first week day of an office period (Parish.MassDay 1, Monday).</summary>
        public const byte FirstWeekDay = 1;

        /// <summary>The last week day of an office period (Parish.MassDay 7, Sunday).</summary>
        public const byte LastWeekDay = 7;

        /// <summary>The longest team name (Parish.WorshipTeam.Name, nvarchar(100)).</summary>
        public const int TeamNameMaxLength = 100;

        /// <summary>The most members one team may have.</summary>
        public const int MembersMax = 100;

        /// <summary>The longest worship role name (Parish.WorshipRole.Name, nvarchar(50)).</summary>
        public const int RoleNameMaxLength = 50;

        /// <summary>The sort column of the service date (the default of the services list, latest first).</summary>
        public const string SortByServiceDate = "serviceDate";

        /// <summary>The sort column of the title (the services and the templates lists).</summary>
        public const string SortByTitle = "title";

        /// <summary>The sort column of the date a service became a template (the default of the templates list, latest first).</summary>
        public const string SortByTemplatedAt = "templatedAt";
    }
}
