namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// One page of a portal that the access notice can name although the chat cannot make a change on it: the page (its menu feature), its title as the menu shows it and the words a user says for what it holds.
    /// </summary>
    public sealed class AIAccessPage
    {
        /// <summary>Gets the portal the page belongs to: diocese or parish.</summary>
        public required string Portal { get; init; }

        /// <summary>Gets the feature id of the page in the portal (<c>DioceseFeature</c> or <c>ParishFeature</c>).</summary>
        public required int FeatureId { get; init; }

        /// <summary>Gets the title of the page as the portal's menu shows it (Title Case).</summary>
        public required string PageTitle { get; init; }

        /// <summary>Gets the words, or short phrases of words, a user says for what the page holds, in comparable form (lower case, accents removed, the n with tilde kept, punctuation as a space).</summary>
        public required IReadOnlyList<string> Nouns { get; init; }
    }

    /// <summary>
    /// The feature ids of the portal pages of <see cref="AIPageAccessCatalog"/>: the ids of <c>DioceseFeature</c> and <c>ParishFeature</c>. This service never references another service's project, so the ids are repeated here and
    /// a test reads the portals' own lists to keep them equal.
    /// </summary>
    public static class AIPageFeatureIds
    {
        /// <summary>The Diocese portal pages.</summary>
        public static class Diocese
        {
            /// <summary>The Bishop's Message page.</summary>
            public const int BishopMessage = 6;

            /// <summary>The Parish page.</summary>
            public const int Parish = 10;

            /// <summary>The Mission Parish page.</summary>
            public const int MissionParish = 11;

            /// <summary>The Institutes page.</summary>
            public const int Institutes = 12;

            /// <summary>The Pastors Details page.</summary>
            public const int Pastors = 14;

            /// <summary>The Religious Men page.</summary>
            public const int ReligiousMen = 15;

            /// <summary>The Religious Women page.</summary>
            public const int ReligiousWomen = 16;

            /// <summary>The Staff Details page.</summary>
            public const int Staff = 17;

            /// <summary>The Programs page.</summary>
            public const int Programs = 41;

            /// <summary>The Seminarians page.</summary>
            public const int Seminarians = 43;

            /// <summary>The News page.</summary>
            public const int News = 59;

            /// <summary>The Events page.</summary>
            public const int Events = 60;

            /// <summary>The Newsletter page.</summary>
            public const int Newsletter = 61;

            /// <summary>The Circulars page.</summary>
            public const int Circulars = 62;
        }

        /// <summary>The Parish portal pages.</summary>
        public static class Parish
        {
            /// <summary>The Families page.</summary>
            public const int Families = 5;

            /// <summary>The Members page.</summary>
            public const int Members = 6;

            /// <summary>The Staff page.</summary>
            public const int Staff = 7;

            /// <summary>The Baptism page.</summary>
            public const int Baptism = 9;

            /// <summary>The Holy Eucharist page.</summary>
            public const int Eucharist = 10;

            /// <summary>The Confirmation page.</summary>
            public const int Confirmation = 11;

            /// <summary>The Matrimony page.</summary>
            public const int Matrimony = 12;

            /// <summary>The Anointing Of The Sick page.</summary>
            public const int AnointingOfTheSick = 14;

            /// <summary>The Bereavement And Funerals page.</summary>
            public const int Funerals = 15;

            /// <summary>The Newsletters page.</summary>
            public const int Newsletters = 20;

            /// <summary>The Mass Schedule page.</summary>
            public const int MassSchedule = 57;

            /// <summary>The Mass Requests page.</summary>
            public const int MassRequests = 62;

            /// <summary>The Pastor Message page.</summary>
            public const int PastorMessage = 91;

            /// <summary>The News page.</summary>
            public const int News = 114;

            /// <summary>The Events page.</summary>
            public const int Events = 115;

            /// <summary>The Circulars page.</summary>
            public const int Circulars = 116;
        }
    }

    /// <summary>
    /// The closed list of the portal pages, outside the action catalog, on which the chat can still tell a user that their role has no Read/Write right ("add a family", "edit an event"). The chat cannot make these changes; this only
    /// lets it say, with no model call, that the role has no access and whom to ask. A page is listed only with words that name it without doubt; the right is read fresh from the same function as the offer and the portals'
    /// own access check, so the notice never grants anything and the portal still refuses what the role may not do.
    /// </summary>
    public static class AIPageAccessCatalog
    {
        /// <summary>
        /// Every page of both portals.
        /// </summary>
        public static IReadOnlyList<AIAccessPage> All { get; } =
        [
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.BishopMessage, PageTitle = "Bishop's Message", Nouns = ["bishop message", "bishops message", "mensaje del obispo"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.Parish, PageTitle = "Parish", Nouns = ["parish", "parishes", "parroquia", "parroquias"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.Pastors, PageTitle = "Pastors Details", Nouns = ["pastor", "pastors", "priest", "priests", "parroco", "parrocos", "sacerdote", "sacerdotes"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.ReligiousMen, PageTitle = "Religious Men", Nouns = ["religious man", "religious men", "religioso", "religiosos"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.ReligiousWomen, PageTitle = "Religious Women", Nouns = ["religious woman", "religious women", "religiosa", "religiosas"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.Staff, PageTitle = "Staff Details", Nouns = ["staff", "empleado", "empleados"] },
            new() { Portal = AIChatLimits.DiocesePortal, FeatureId = AIPageFeatureIds.Diocese.Seminarians, PageTitle = "Seminarians", Nouns = ["seminarian", "seminarians", "seminarista", "seminaristas"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Families, PageTitle = "Families", Nouns = ["family", "families", "familia", "familias"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Members, PageTitle = "Members", Nouns = ["member", "members", "parishioner", "parishioners", "miembro", "miembros", "feligres", "feligreses"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Staff, PageTitle = "Staff", Nouns = ["staff", "empleado", "empleados"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Baptism, PageTitle = "Baptism", Nouns = ["baptism", "baptisms", "bautismo", "bautismos"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Eucharist, PageTitle = "Holy Eucharist", Nouns = ["holy eucharist", "eucharist", "first communion", "eucaristia", "primera comunion"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Confirmation, PageTitle = "Confirmation", Nouns = ["confirmation", "confirmations", "confirmacion", "confirmaciones"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Matrimony, PageTitle = "Matrimony", Nouns = ["matrimony", "marriage", "marriages", "wedding", "weddings", "matrimonio", "matrimonios", "boda", "bodas"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.AnointingOfTheSick, PageTitle = "Anointing Of The Sick", Nouns = ["anointing of the sick", "anointing", "unccion de los enfermos"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.Funerals, PageTitle = "Bereavement And Funerals", Nouns = ["funeral", "funerals", "bereavement", "funerales"] },
            new() { Portal = AIChatLimits.ParishPortal, FeatureId = AIPageFeatureIds.Parish.MassSchedule, PageTitle = "Mass Schedule", Nouns = ["mass schedule", "mass time", "mass times", "horario de misas", "horario de misa"] }
        ];

        /// <summary>
        /// Returns the pages of one portal.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <returns>The pages of the portal; empty for any other value.</returns>
        public static IReadOnlyList<AIAccessPage> ForPortal(string? portal)
        {
            return [.. All.Where(page => string.Equals(page.Portal, portal, StringComparison.Ordinal))];
        }
    }
}
