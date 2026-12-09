namespace CatholicConnect.Unified
{
    /// <summary>
    /// HTTP verb categories that control how ResultArgsHandler fills in a result's status code and message.
    /// </summary>
    public enum APIHttpType
    {
        /// <summary>Read of a record or list.</summary>
        HttpGet = 1,

        /// <summary>Create or save.</summary>
        HttpPost = 2,

        /// <summary>Delete.</summary>
        HttpDelete = 3,

        /// <summary>Update.</summary>
        HttpPut = 4,

        /// <summary>Query operation that returns data.</summary>
        HttpQuery = 5
    }

    /// <summary>
    /// Numeric status codes placed in ResultArgs.StatusCode. Values 200 and above mostly mirror HTTP codes;
    /// a few are application-specific (203 to 206, -99, -1, 0).
    /// </summary>
    public static class ErrorCodes
    {
        public const int Success = 200;
        public const int Created = 201;
        public const int Updated = 202;
        public const int Failed = 203;
        public const int NoRecordFound = 204;
        public const int Deleted = 205;
        public const int Exist = 206;
        public const int CustomMessage = 102;
        public const int BadRequest = 400;
        public const int UnAuthorized = 401;
        public const int Forbidden = 403;
        public const int NotFound = 404;
        public const int RequestTimeOut = 408;
        public const int Conflict = 409;
        public const int PreconditionFailed = 412;
        public const int PayloadTooLarge = 413;
        public const int UnsupportedMediaType = 415;
        public const int UnprocessableEntity = 422;
        public const int InternalServerError = 500;
        public const int AlreadyExist = -99;
        public const int NoRowsAffected = 0;
        public const int NotExist = -1;
    }

    /// <summary>
    /// User-facing text returned in ResultArgs.StatusMessage.
    /// </summary>
    public static class ErrorMessages
    {
        public const string Success = "Success";
        public const string DataRetrievedSuccessfully = "Data retrieved successfully.";
        public const string SavedSuccessfully = "Saved successfully.";
        public const string UpdatedSuccessfully = "Updated successfully.";
        public const string Failed = "Failed";
        public const string Exist = "Record already exists.";
        public const string NoRecordFound = "No record found.";
        public const string SaveFailed = "Failed to save record.";
        public const string DeleteSuccess = "Deleted successfully.";
        public const string DeleteFailed = "Failed to delete record.";
        public const string InternalServerError = "An internal server error occurred.";
        public const string UnAuthorized = "Unauthorized access.";
        public const string Forbidden = "You do not have permission to perform this action.";
        public const string BadRequest = "Invalid request.";
        public const string RequestTooLarge = "The request is too large.";
        public const string NotFound = "Resource not found.";
        public const string UnknownError = "An unknown error occurred.";
        public const string Undefined = "Undefined error.";

        /// <summary>Signing in to a remote service failed; {0} is the HTTP status code.</summary>
        public const string HttpTokenLoginFailed = "Remote service sign-in failed (HTTP {0}).";
    }

    /// <summary>
    /// User-facing validation texts shared by every list query (see PagedQueryDTOValidator). Feature-specific validation text lives in
    /// the service's own message catalog.
    /// </summary>
    public static class ValidationMessages
    {
        public const string PageNumberInvalid = "Page number must be greater than zero.";
        public const string PageNumberTooLarge = "Page number is out of range.";
        public const string PageSizeInvalid = "Page size is out of range.";
        public const string SearchTooLong = "Search text is too long.";
        public const string SortByInvalid = "Sort column is not valid.";
    }

    /// <summary>
    /// Log text of the audit entries written by BaseController.AuditSeriLog.
    /// </summary>
    public static class AuditLogMessages
    {
        /// <summary>Message template of an audit entry; the caller's text is the {AuditMessage} property.</summary>
        public const string EntryTemplate = "{" + Constant.LogProperty.AuditMessage + "}";

        /// <summary>Text of an audit entry when the caller gives none.</summary>
        public const string DefaultMessage = "Audit";
    }

    /// <summary>
    /// Text of the exceptions thrown by the shared projects (configuration, files, encryption, remote sign-in).
    /// A template holds numbered placeholders ({0}) that the thrower fills in; the text is never sent to a client.
    /// </summary>
    public static class ExceptionMessages
    {
        /// <summary>The JWTSetting section is missing from the configuration.</summary>
        public const string JwtSettingMissing = "JWTSetting configuration section is missing.";

        /// <summary>The JWT signing key is empty or too short; {0} is the minimum length.</summary>
        public const string JwtSecurityKeyTooShort = "JWTSetting:SecurityKey must be configured with at least {0} characters.";

        /// <summary>A connection string is missing; {0} is its name.</summary>
        public const string ConnectionStringMissing = "ConnectionStrings:{0} is not configured.";

        /// <summary>The common document folder is empty; {0} is the settings section.</summary>
        public const string DocBasePathMissing = "{0}:Doc_BasePath is not configured.";

        /// <summary>The portal folder a host set for its files is not a single folder name.</summary>
        public const string PortalFolderInvalid = "The portal folder of ApplicationFilePath must be a single folder name.";

        /// <summary>The path of a file operation would leave the service's file root.</summary>
        public const string PathOutsideBaseFolder = "The path is outside the configured base folder.";

        /// <summary>A stream handed to the file service holds no bytes.</summary>
        public const string StreamEmpty = "Stream is empty.";

        /// <summary>An uploaded file has no name or no content.</summary>
        public const string FileInvalid = "File is invalid.";

        /// <summary>An uploaded file was written as an empty file; {0} is its name.</summary>
        public const string UploadWrittenEmpty = "Uploaded file '{0}' was written as 0 bytes.";

        /// <summary>The remote token URL is not an absolute address.</summary>
        public const string TokenUrlNotAbsolute = "TokenUrl must be an absolute URL.";

        /// <summary>An encrypted value is shorter than its nonce and tag.</summary>
        public const string EncryptedValueTooShort = "The encrypted value is too short.";

        /// <summary>The encryption key has the wrong size; {0} is the required byte count.</summary>
        public const string EncryptionKeyWrongSize = "The encryption key must be {0} bytes (256 bits) as Base64 text.";
    }

    /// <summary>
    /// Log templates written when calling remote HTTP services.
    /// </summary>
    public static class HttpClientLogMessages
    {
        /// <summary>The sign-in request to a remote service was refused.</summary>
        public const string TokenRequestFailed = "Token request to the remote service failed with HTTP {StatusCode}";

        /// <summary>The remote service accepted the sign-in but the response carries no token.</summary>
        public const string TokenMissingInResponse = "The remote service answered HTTP {StatusCode} but the response contains no token";
    }

    /// <summary>
    /// Log templates of the legacy sync client (CatholicConnect.Core LegacyDioceseSyncClient, owner decisions O16 and O17), shared by the ParishAcutis,
    /// Diocese and Parish APIs. They carry the action and ids only: never a password, a token, a name or an e-mail.
    /// </summary>
    public static class LegacyDioceseSyncLogMessages
    {
        /// <summary>The LegacyDioceseApi section has no usable BaseUrl or SyncSigningKey: no legacy sync call is made (logged once per process).</summary>
        public const string NotConfigured = "LegacyDioceseApi:BaseUrl or LegacyDioceseApi:SyncSigningKey is not set: nothing is copied to the legacy school system";

        /// <summary>The legacy API answered an error status.</summary>
        public const string CallRefused = "Legacy sync call {Action} answered HTTP {StatusCode}";

        /// <summary>The legacy API could not be reached, timed out or answered something that is not JSON.</summary>
        public const string CallFailed = "Legacy sync call {Action} failed";

        /// <summary>The legacy API answered success without the expected ids.</summary>
        public const string AnswerIncomplete = "Legacy sync call {Action} answered HTTP {StatusCode} without the expected ids";
    }

    /// <summary>
    /// Log templates written by the SMTP mail services.
    /// </summary>
    public static class SmtpLogMessages
    {
        /// <summary>Mail sending is switched off by SendMailFlag.</summary>
        public const string SendSkipped = "SMTP send skipped (SendMailFlag disabled). To={To}";

        /// <summary>Sending is on but the server or user name is missing.</summary>
        public const string NotConfigured = "SMTP is enabled but server/username is not configured.";

        /// <summary>A mail was sent.</summary>
        public const string MailSent = "SMTP mail sent to {To}";

        /// <summary>A file could not be attached.</summary>
        public const string AttachmentFailed = "Error while attaching file";

        /// <summary>Sending a mail failed.</summary>
        public const string SendFailed = "Error while sending mail";
    }

    /// <summary>
    /// Findings of the Swagger documentation check (SwaggerDocsInspector). Each text follows the controller name, or the controller and action name, that the inspector puts in front of it.
    /// </summary>
    public static class SwaggerDocsMessages
    {
        /// <summary>A controller has no ApiExplorerSettings group name, so it would appear in every Swagger document.</summary>
        public const string MissingGroupName = "[ApiExplorerSettings(GroupName = ...)] is missing.";

        /// <summary>A controller has no SwaggerTag description, so its section of the documentation has no text.</summary>
        public const string MissingTagDescription = "[SwaggerTag(description)] is missing or empty.";

        /// <summary>An action has no SwaggerOperation summary.</summary>
        public const string MissingSummary = "[SwaggerOperation(Summary = ...)] is missing or empty.";

        /// <summary>An action has no SwaggerOperation description.</summary>
        public const string MissingDescription = "[SwaggerOperation(Description = ...)] is missing or empty.";
    }
}
