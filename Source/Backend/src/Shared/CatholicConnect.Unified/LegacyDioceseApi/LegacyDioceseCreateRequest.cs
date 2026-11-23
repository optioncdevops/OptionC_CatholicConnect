namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Body of the legacy CatholicConnectSync/CreateDiocese call: a diocese created in Catholic Connect and its administrator (owner decision O16).
    /// The legacy login gets the administrator's e-mail as user name, the name and the password. The password lives only in this object for the call;
    /// it is never logged or stored by Catholic Connect outside its own encrypted column.
    /// </summary>
    public class LegacyDioceseCreateRequest: LegacyDioceseBaseRequest
    {
        /// <summary>Gets or sets the administrator's first name.</summary>
        public string AdminFirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the administrator's last name.</summary>
        public string AdminLastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the administrator's e-mail (the legacy user name; the legacy accepts at most 50 characters).</summary>
        public string AdminEmail { get; set; } = string.Empty;

        /// <summary>Gets or sets the password of the legacy login (the administrator's typed password, or a random one on a retry).</summary>
        public string Password { get; set; } = string.Empty;
    }
}
