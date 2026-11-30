namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CfrSync
{
    /// <summary>
    /// The counts of one entity type (ParishAcutis.usp_CfrSync_Manage ActionId 1).
    /// </summary>
    public class CfrSyncEntityCountResult
    {
        /// <summary>
        /// Gets or sets the entity type name: Diocese, Parish, Mission, DioceseUser or ParishUser.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how many entities of this type can be pushed (deleted ones are not counted).
        /// </summary>
        public int Total { get; set; }

        /// <summary>
        /// Gets or sets how many were accepted by CFR in their latest push.
        /// </summary>
        public int Synced { get; set; }

        /// <summary>
        /// Gets or sets how many were refused by CFR (or could not be sent) in their latest push.
        /// </summary>
        public int Failed { get; set; }

        /// <summary>
        /// Gets or sets how many were skipped in their latest push.
        /// </summary>
        public int Skipped { get; set; }

        /// <summary>
        /// Gets or sets how many were never pushed.
        /// </summary>
        public int NotSynced { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) of the latest push of any entity of this type, or null.
        /// </summary>
        public DateTime? LastProcessedDate { get; set; }
    }

    /// <summary>
    /// The overview at the top of the CFR Sync page: whether CFR is configured, the batch size, the time of the last push and the counts per entity type.
    /// </summary>
    public class CfrSyncStatusResult
    {
        /// <summary>
        /// Gets or sets the kind of page the overview is for.
        /// </summary>
        public CfrSyncKind Kind { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the CFR base URL and the client id and client secret of the identity of this kind are all set (the values themselves are never returned).
        /// </summary>
        public bool IsConfigured { get; set; }

        /// <summary>
        /// Gets or sets the most source rows one RunCfrSync call processes.
        /// </summary>
        public int BatchSize { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) of the latest push of any entity, or null when nothing was pushed yet.
        /// </summary>
        public DateTime? LastRunDate { get; set; }

        /// <summary>
        /// Gets or sets the counts per entity type, always the four types in the order Diocese, Parish, Mission, User.
        /// </summary>
        public List<CfrSyncEntityCountResult> Entities { get; set; } = [];
    }

    /// <summary>
    /// One row of the CFR sync list: an entity with the status of its latest push (ParishAcutis.usp_CfrSync_Manage ActionId 2).
    /// </summary>
    public class CfrSyncListResult
    {
        /// <summary>
        /// Gets or sets the entity type name: Diocese, Parish, Mission, DioceseUser or ParishUser.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity (a user row: the account id).
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the entity belongs to.
        /// </summary>
        public int ParentDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the row: the id as text, or "diocese:{id}" / "parish:{id}" for an administrator (the organisation he administers).
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status of the latest push: Synced, Failed, Skipped or Not Synced.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail of the row (a user's sign-in e-mail, an organization's contact e-mail), or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the outcome of the latest push (Created, Updated, NoChange or Skipped), or null.
        /// </summary>
        public string? LastOutcome { get; set; }

        /// <summary>
        /// Gets or sets the CFR error code of the latest push, or null.
        /// </summary>
        public string? LastErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the reason of the latest failed or skipped push, or null.
        /// </summary>
        public string? LastErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) of the latest push, or null when the entity was never pushed.
        /// </summary>
        public DateTime? LastProcessedDate { get; set; }
    }

    /// <summary>
    /// One audit row of an entity (ParishAcutis.usp_CfrSync_Manage ActionId 5). It never holds a password.
    /// </summary>
    public class CfrSyncAuditResult
    {
        /// <summary>
        /// Gets or sets the audit row id.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the run the row belongs to.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets the entity type name.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity.
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the entity belongs to, or null.
        /// </summary>
        public int? ParentDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row, or null.
        /// </summary>
        public string? DisplayName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether CFR accepted the push.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the outcome (Created, Updated, NoChange or Skipped), or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the CFR error code, or null.
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed or skipped row, or null.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the time (UTC) of the push.
        /// </summary>
        public DateTime ProcessedDate { get; set; }

        /// <summary>
        /// Gets or sets the Acutis user who triggered the run, or null.
        /// </summary>
        public int? TriggeredBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the row records a dry run.
        /// </summary>
        public bool DryRun { get; set; }
    }

    /// <summary>
    /// One row to push, read by ParishAcutis.usp_CfrSync_Manage ActionId 3 (the only place a password is read, and only on the user rows). It is a repository and service value:
    /// no endpoint returns it, and its password is never serialized.
    /// </summary>
    public class CfrSyncSourceResult
    {
        /// <summary>
        /// Gets or sets the push stage (CfrSyncStage): 1 diocese, 2 main parish, 3 mission, 4 diocese administrator, 5 parish administrator.
        /// </summary>
        public int Stage { get; set; }

        /// <summary>
        /// Gets or sets the entity type name: Diocese, Parish, Mission, DioceseUser or ParishUser.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity (a user row: the account id).
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the diocese or parish id the row is ordered by (a user row: the organisation he administers).
        /// </summary>
        public int OrgId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the entity belongs to.
        /// </summary>
        public int DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the main parish of a mission parish (and of the administrator of a mission), or null.
        /// </summary>
        public int? MainParishId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the diocese or parish name.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the diocese code.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the country name.
        /// </summary>
        public string? CountryName { get; set; }

        /// <summary>
        /// Gets or sets the e-mail of the diocese or parish, or the sign-in e-mail of an administrator.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the contact phone: the mobile number, else the phone or landline.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the website.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the vicariate name of a parish.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the name of the administrator of a diocese or parish.
        /// </summary>
        public string? ContactPerson { get; set; }

        /// <summary>
        /// Gets or sets the first name of an administrator.
        /// </summary>
        public string? FirstName { get; set; }

        /// <summary>
        /// Gets or sets the last name of an administrator.
        /// </summary>
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the administrator account is active.
        /// </summary>
        public bool? IsActive { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the administrator account is locked.
        /// </summary>
        public bool? IsLocked { get; set; }

        /// <summary>
        /// Gets or sets the password of an administrator in clear, read in SQL Server; null on every other row. Never serialized, logged or audited.
        /// </summary>
        [JsonIgnore]
        public string? Password { get; set; }

        /// <summary>
        /// Gets or sets the latest push of the parent (1 synced, 0 not), or null when the parent was never pushed or is not part of the scope.
        /// </summary>
        public int? ParentState { get; set; }

        /// <summary>
        /// Gets or sets the rows of the scope after the last row of the batch (the same value on every row).
        /// </summary>
        public int Remaining { get; set; }
    }

    /// <summary>
    /// The answer of the CFR DataSync API to one request (the HTTP client never throws for a non-2xx answer; it reports it here).
    /// </summary>
    public class CfrDataSyncHttpResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the answer was a 2xx.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the HTTP status code.
        /// </summary>
        public int StatusCode { get; set; }

        /// <summary>
        /// Gets or sets the outcome CFR reported in resultData.outcome (Created, Updated, NoChange), or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the CFR error code of a refused request (the "code" entry of its errors list, for example DIOCESE_NOT_ONBOARDED), or null.
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the start of the body of a refused request (cut to CfrSyncLimits.ErrorBodyMaxLength), or null on success.
        /// </summary>
        public string? ErrorBody { get; set; }
    }

    /// <summary>
    /// The JSON answer of the CFR DataSync API, read for the outcome and the error code only.
    /// </summary>
    public class CfrDataSyncAnswer
    {
        /// <summary>
        /// Gets or sets the data of the answer.
        /// </summary>
        public CfrDataSyncAnswerData? ResultData { get; set; }

        /// <summary>
        /// Gets or sets the errors of a refused request.
        /// </summary>
        public List<CfrDataSyncAnswerError>? Errors { get; set; }
    }

    /// <summary>
    /// The data of an answer of the CFR DataSync API: the outcome of the upsert.
    /// </summary>
    public class CfrDataSyncAnswerData
    {
        /// <summary>
        /// Gets or sets the outcome: Created, Updated or NoChange.
        /// </summary>
        public string? Outcome { get; set; }
    }

    /// <summary>
    /// One error of a refused request of the CFR DataSync API: a field name and a message ("code" and the error code for a business refusal).
    /// </summary>
    public class CfrDataSyncAnswerError
    {
        /// <summary>
        /// Gets or sets the field the error is about, or "code" for the error code.
        /// </summary>
        public string? Field { get; set; }

        /// <summary>
        /// Gets or sets the error message or code.
        /// </summary>
        public string? Message { get; set; }
    }

    /// <summary>
    /// One row of a batch as the page sees it: the entity, what happened and why. It never holds a password.
    /// </summary>
    public class CfrSyncRowResult
    {
        /// <summary>
        /// Gets or sets the entity type name: Diocese, Parish, Mission, DioceseUser or ParishUser.
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Catholic Connect id of the entity.
        /// </summary>
        public int EntityId { get; set; }

        /// <summary>
        /// Gets or sets the diocese the entity belongs to.
        /// </summary>
        public int ParentDioceseId { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name shown for the row.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets what happened: Synced, Failed, Skipped, or Would Send in a dry run.
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the outcome CFR reported (Created, Updated, NoChange), Skipped, or null.
        /// </summary>
        public string? Outcome { get; set; }

        /// <summary>
        /// Gets or sets the error code (a CFR code, or VALIDATION_FAILED for a payload refused before sending), or null.
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets the reason of a failed or skipped row, and the notes of a sent row (a value cut to the CFR limit), or null.
        /// </summary>
        public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the HTTP status CFR answered, or null when CFR was not called.
        /// </summary>
        public int? HttpStatus { get; set; }
    }

    /// <summary>
    /// The answer of one batch of the CFR sync: the counts, the rows, and what the page needs to ask for the next batch.
    /// </summary>
    public class CfrSyncRunResult
    {
        /// <summary>
        /// Gets or sets the run the batch belongs to; send it back with the next batch.
        /// </summary>
        public Guid RunId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the batch was a dry run (CFR not called, no audit written).
        /// </summary>
        public bool DryRun { get; set; }

        /// <summary>
        /// Gets or sets how many rows were processed.
        /// </summary>
        public int Processed { get; set; }

        /// <summary>
        /// Gets or sets how many rows were accepted by CFR (in a dry run: how many would be sent).
        /// </summary>
        public int Succeeded { get; set; }

        /// <summary>
        /// Gets or sets how many rows were refused or could not be sent.
        /// </summary>
        public int Failed { get; set; }

        /// <summary>
        /// Gets or sets how many rows were skipped.
        /// </summary>
        public int Skipped { get; set; }

        /// <summary>
        /// Gets or sets how many rows of the scope are left after this batch.
        /// </summary>
        public int Remaining { get; set; }

        /// <summary>
        /// Gets or sets the cursor to send with the next batch, or null when nothing remains.
        /// </summary>
        public string? NextCursor { get; set; }

        /// <summary>
        /// Gets or sets the rows of the batch, in the push order.
        /// </summary>
        public List<CfrSyncRowResult> Rows { get; set; } = [];
    }
}
