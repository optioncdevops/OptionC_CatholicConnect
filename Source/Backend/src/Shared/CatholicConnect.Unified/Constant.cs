namespace CatholicConnect.Unified
{
    /// <summary>
    /// Shared constants used across the solution: route templates, configuration names, Swagger metadata and JWT claim names.
    /// </summary>
    public static class Constant
    {
        /// <summary>
        /// Content type values used in API attributes.
        /// </summary>
        public static class InputType
        {
            public const string ApplicationJson = "application/json";
        }

        /// <summary>
        /// Route template and versioning values for API controllers.
        /// </summary>
        public static class ApiRouteConstants
        {
            public const string APIController = "api/v1/[controller]/[action]";

            /// <summary>
            /// The route of the Diocese calls forwarded to the legacy OptionC Diocese API (LegacyDioceseController): absolute, so the APIController
            /// route of BaseController is not combined with it; the legacy controller and action are route values.
            /// </summary>
            public const string LegacyForward = "~/api/v1/Legacy/{legacyController}/{legacyAction}";

            /// <summary>The start of every route of the legacy OptionC APIs; a forwarded call goes to LegacyApiPrefix + "{Controller}/{Action}".</summary>
            public const string LegacyApiPrefix = "/api/v1/";
            public const string VersionV1 = "1";
        }

        /// <summary>
        /// Names of the connection strings in configuration.
        /// </summary>
        public static class DBConnectionName
        {
            public const string ConnString = "ConnString";
            public const string AuditLogDB = "AuditLogDB";

            /// <summary>
            /// The Event and Donor database (optionccom_ed) for a service whose own ConnString points elsewhere: ParishAcutis manages the organisations there through IEdDapperHandler.
            /// </summary>
            public const string EdConnString = "EdConnString";
        }

        /// <summary>
        /// Paging defaults and limits shared by every server-side list: the query, its validator and the frontend page sizes use these values.
        /// </summary>
        public static class Paging
        {
            public const int DefaultPageNumber = 1;

            /// <summary>The highest page number a list accepts; with <see cref="MaxPageSize"/> it keeps (PageNumber - 1) * PageSize far below the int range of OFFSET.</summary>
            public const int MaxPageNumber = 100000;

            public const int DefaultPageSize = 10;
            public const int MinPageSize = 1;
            public const int MaxPageSize = 100;
            public const int MaxSearchLength = 100;
            public const int MaxSortByLength = 50;

            /// <summary>A sort column name: letters, digits and underscores, starting with a letter. The name is matched against a whitelist in the procedure, never put into SQL text.</summary>
            public const string SortByPattern = "^[A-Za-z][A-Za-z0-9_]*$";
        }

        /// <summary>
        /// Names of the configuration sections shared by the hosts.
        /// </summary>
        public static class ConfigSection
        {
            public const string JWTSetting = "JWTSetting";
            public const string Cors = "Cors";
            public const string Gateway = "Gateway";
        }

        /// <summary>
        /// Names of the CORS policies.
        /// </summary>
        public static class CorsPolicy
        {
            public const string AllowSpecificOrigins = "AllowSpecificOrigins";
        }

        /// <summary>
        /// Metadata shown on each generated Swagger document.
        /// </summary>
        public static class SwaggerDocs
        {
            public const string Description = "The {0} API enables applications to securely read and write data through a RESTful interface.";
            public const string ContactName = "Catholic Connect";
            public const string Version = "v1";
        }

        /// <summary>
        /// Names of the Swagger documents (API groups) used in ApiExplorerSettings group names; one per microservice.
        /// </summary>
        public static class SwaggerModuleDoc
        {
            /// <summary>Path on every API host that lists the names of its Swagger documents; the gateway reads it.</summary>
            public const string DocListPath = "/swagger/docs.json";

            public const string ParishAcutis = "ParishAcutis";
            public const string Diocese = "Diocese";
            public const string Parish = "Parish";
            public const string Event = "Event";
            public const string Donor = "Donor";
            public const string Congregation = "Congregation";
            public const string Report = "Report";
            public const string Institution = "Institution";
            public const string JobPortal = "JobPortal";
            public const string AIAssistant = "AIAssistant";
            public const string Seminary = "Seminary";
        }

        /// <summary>
        /// Names used for the Serilog log files (serilogs/{name}_.log) and the audit-database tables of each host.
        /// </summary>
        public static class LogName
        {
            public const string Gateway = "Gateway";
            public const string ParishAcutis = "ParishAcutis";
            public const string Diocese = "Diocese";
            public const string Parish = "Parish";
            public const string Event = "Event";
            public const string Donor = "Donor";
            public const string Congregation = "Congregation";
            public const string Report = "Report";
            public const string Institution = "Institution";
            public const string JobPortal = "JobPortal";
            public const string AIAssistant = "AIAssistant";
            public const string Seminary = "Seminary";
        }

        /// <summary>
        /// Names of the Serilog event properties that the audit-log tables read. The code that pushes a property
        /// (BaseController, LoggingContextMiddleware) and the code that maps it to a column or filter (SerilogExtension)
        /// both use these names, so they cannot drift apart.
        /// </summary>
        public static class LogProperty
        {
            public const string UserId = "UserId";
            public const string ControllerName = "ControllerName";
            public const string ActionName = "ActionName";
            public const string ChangeData = "ChangeData";
            public const string AuditMessage = "AuditMessage";

            /// <summary>User id written for a request that has no signed-in user.</summary>
            public const string AnonymousUser = "Anonymous";
        }

        /// <summary>
        /// Text used when describing the JWT bearer security scheme in Swagger.
        /// </summary>
        public static class JWTDocs
        {
            public const string Description = "JWT Authorization header using the Bearer scheme";
            public const string Bearer = "Bearer";
            public const string Authorization = "Authorization";
        }

        /// <summary>
        /// Values of the portal claim (<see cref="SessionField.Portal"/>) and the portal codes of the knowledge catalog.
        /// </summary>
        public static class PortalName
        {
            /// <summary>The Diocese portal.</summary>
            public const string Diocese = "diocese";

            /// <summary>The Parish portal.</summary>
            public const string Parish = "parish";
        }

        /// <summary>
        /// Names of the claims stored in the JWT access token.
        /// </summary>
        public static class SessionField
        {
            public const string UserId = "UserId";
            public const string UserName = "UserName";
            public const string Email = "Email";
            public const string FirstName = "FirstName";
            public const string LastName = "LastName";
            public const string RoleId = "RoleId";

            /// <summary>Claim holding the identifier of the diocese the signed-in user works in; it scopes every Diocese API query.</summary>
            public const string DioceseId = "DioceseId";

            /// <summary>Claim holding the identifier of the parish the signed-in user works in; it scopes every Parish API query. Only the Parish service writes it.</summary>
            public const string ParishId = "ParishId";

            /// <summary>Claim holding the identifier of the organisation the signed-in user works in (0 for none, for example a Donor SuperAdmin); it scopes every Donor API query. Only the Donor service writes it.</summary>
            public const string OrganizationId = "OrganizationId";

            /// <summary>Claim holding the congregation of a Congregation portal account; it scopes every portal query. Only the Congregation service writes it, in its own tokens (audience {Audience}.Congregation).</summary>
            public const string CongregationId = "CongregationId";

            /// <summary>Claim holding the province a Congregation portal account works in (0 for every presence of the congregation). Only the Congregation service writes it.</summary>
            public const string ProvinceId = "ProvinceId";

            /// <summary>Claim holding the house of a Local Superior of the Congregation portal (0 for a Provincial). Only the Congregation service writes it.</summary>
            public const string HouseId = "HouseId";

            /// <summary>Claim holding the role of a portal account: Congregation portal 1 Provincial, 2 Local Superior; Institution portal 1 Institution Admin, 2 Staff (0 in the choice token of an account with several institutions); Seminary Portal 1 Staff, 2 Seminarian. Only the Congregation, Institution and Seminary services write it, each in its own tokens.</summary>
            public const string PortalRole = "PortalRole";

            /// <summary>Claim holding the institution an Institution portal account signed in to (0 in the choice token issued before Choose Your Institution); it scopes every Institution portal query. Only the Institution service writes it, in its own tokens (audience {Audience}.Institution).</summary>
            public const string InstitutionId = "InstitutionId";
            /// <summary>Claim holding how a Job Portal session was opened (1 CFR launch, 2 password sign-in); a password session reaches only its own account. Only the JobPortal service writes it.</summary>
            public const string SignInMethod = "SignInMethod";

            /// <summary>Claim holding the seminary a Seminary Portal account has entered (0 before the person chose one). Only the Seminary service writes it, in its own tokens (audience {Audience}.Seminary); in those tokens UserId is a Seminary.UserAccount id, not a dbo.UserDetails id.</summary>
            public const string SeminaryId = "SeminaryId";

            /// <summary>Claim holding the Seminary.Staff row of a staff member of the Seminary Portal in the entered seminary (0 for a seminarian). Only the Seminary service writes it.</summary>
            public const string StaffId = "StaffId";

            /// <summary>Claim holding the Seminary.Seminarian row of a seminarian of the Seminary Portal in the entered seminary (0 for staff). Only the Seminary service writes it.</summary>
            public const string SeminarianId = "SeminarianId";

            /// <summary>Claim holding the portal the user signed in to: <see cref="PortalName.Diocese"/> or <see cref="PortalName.Parish"/>. Only the Diocese and the Parish service write it, so a token of another portal (Event, which shares the audience) carries none and the AI chat refuses it.</summary>
            public const string Portal = "Portal";
        }
    }
}
