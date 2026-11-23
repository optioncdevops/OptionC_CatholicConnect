namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.LegacySync
{
    /// <summary>
    /// The columns a diocese and a parish read for the legacy sync share (owner decisions O16 to O18): identity, name, address, contact, deleted flag and the
    /// legacy id of the diocese (dbo.LegacyDioceseXref). Never a password.
    /// </summary>
    public class LegacySyncBaseResult
    {
        /// <summary>Gets or sets the row identifier (dbo.Diocese.Id or dbo.Parish.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first address line.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state code.</summary>
        public string? StateCode { get; set; }

        /// <summary>Gets or sets the postal code.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the phone (a diocese: phone, else mobile; a parish: landline, else mobile).</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the web address.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets a value indicating whether the row is deleted.</summary>
        public bool IsDeleted { get; set; }

        /// <summary>Gets or sets the legacy diocese id of the diocese (of the parish's diocese for a parish), or null when it is not linked.</summary>
        public int? LegacyDioceseId { get; set; }
    }

    /// <summary>
    /// One diocese as dbo.usp_LegacySync_GetDiocese returns it (script 156): the values its legacy diocese is created or updated from and its administrator.
    /// </summary>
    public class LegacySyncDioceseResult: LegacySyncBaseResult
    {
        /// <summary>Gets or sets the state name (sent when there is no state code).</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the fax number.</summary>
        public string? Fax { get; set; }

        /// <summary>Gets or sets the administrator's first name.</summary>
        public string? AdminFirstName { get; set; }

        /// <summary>Gets or sets the administrator's last name.</summary>
        public string? AdminLastName { get; set; }

        /// <summary>Gets or sets the administrator's e-mail.</summary>
        public string? AdminEmail { get; set; }

        /// <summary>Gets or sets a value indicating whether the diocese is closed (sent to the legacy IsDioceseClosed).</summary>
        public bool IsClosed { get; set; }
    }

    /// <summary>
    /// One parish as dbo.usp_LegacySync_GetParish returns it (script 156): the values its legacy parish is created or updated from and its link.
    /// </summary>
    public class LegacySyncParishResult: LegacySyncBaseResult
    {
        /// <summary>Gets or sets the diocese of the parish.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the main parish of a mission parish, or null for a main parish (a mission parish is never copied).</summary>
        public int? MainParishId { get; set; }

        /// <summary>Gets or sets the parish code (the legacy internal id).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the legacy parish id (dbo.LegacyParishXref), or null when not linked.</summary>
        public int? LegacyParishId { get; set; }
    }

    /// <summary>
    /// One account as dbo.usp_LegacySync_GetUser returns it (script 156, owner decision O17): what its own legacy login is created or updated from, the
    /// legacy diocese of its diocese and its current legacy login. Never a password.
    /// </summary>
    public class LegacySyncUserResult
    {
        /// <summary>Gets or sets the account identifier (dbo.UserDetails.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the account's diocese, or null.</summary>
        public int? DioceseId { get; set; }

        /// <summary>Gets or sets the e-mail (the legacy user name), or null: an account may have none since script 121 (it then gets no legacy login).</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the last name.</summary>
        public string? LastName { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is live, active, not locked and has Diocese portal access.</summary>
        public bool IsUsable { get; set; }

        /// <summary>Gets or sets the legacy diocese of the account's diocese (live, not closed, linked), or null.</summary>
        public int? LegacyDioceseId { get; set; }

        /// <summary>Gets or sets the legacy diocese of the account's current legacy login, or null when it has none.</summary>
        public int? LinkedLegacyDioceseId { get; set; }

        /// <summary>Gets or sets the SiteLoginID of the account's current legacy login, or null when it has none.</summary>
        public int? LegacySiteLoginId { get; set; }

        /// <summary>Gets or sets a value indicating whether Catholic Connect disabled that legacy login.</summary>
        public bool IsDisabled { get; set; }
    }

    /// <summary>
    /// One legacy login in use whose account may no longer use it, as dbo.usp_LegacySync_GetRemovedUsers returns it (script 157, owner decision O18).
    /// </summary>
    public class LegacySyncRemovedUserResult
    {
        /// <summary>Gets or sets the account identifier.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the legacy diocese of the login.</summary>
        public int LegacyDioceseId { get; set; }

        /// <summary>Gets or sets the SiteLoginID of the login.</summary>
        public int LegacySiteLoginId { get; set; }
    }

    /// <summary>
    /// One row of dbo.LegacySyncQueue claimed by the background worker (dbo.usp_LegacySyncQueue_Claim, script 157, owner decision O18).
    /// </summary>
    public class LegacySyncQueueItemResult
    {
        /// <summary>Gets or sets the queue row identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets what the row asks for.</summary>
        public LegacySyncKind Kind { get; set; }

        /// <summary>Gets or sets the diocese or parish the row is about.</summary>
        public int EntityId { get; set; }

        /// <summary>Gets or sets the version of the request when the row was claimed (a newer request for the same row raises it).</summary>
        public int Version { get; set; }

        /// <summary>Gets or sets the failed attempts so far.</summary>
        public int Attempts { get; set; }
    }
}
