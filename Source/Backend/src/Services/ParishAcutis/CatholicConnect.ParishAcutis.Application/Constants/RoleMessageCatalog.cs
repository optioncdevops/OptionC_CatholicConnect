namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// User-facing texts of the Role Details page of the Acutis portal. Title Case sentences ending with a period (rule 0.27).
    /// </summary>
    public static class RoleMessages
    {
        /// <summary>The role name is empty.</summary>
        public const string NameRequired = "Role Name Is Required.";

        /// <summary>The role name is longer than the column.</summary>
        public const string NameTooLong = "Role Name Must Be At Most 50 Characters.";

        /// <summary>The role identifier is missing.</summary>
        public const string IdRequired = "Role Is Required.";

        /// <summary>Another role has the name.</summary>
        public const string NameExists = "A Role With This Name Already Exists.";

        /// <summary>A system role cannot be renamed or deleted.</summary>
        public const string SystemRoleReadOnly = "A System Role Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>Accounts have the role, so it cannot be deleted.</summary>
        public const string InUse = "This Role Is Assigned To Users And Cannot Be Deleted.";
    }

    /// <summary>
    /// The log templates of the Role Details page of the Acutis portal (named placeholders; AppLogger).
    /// </summary>
    public static class RoleLogMessages
    {
        /// <summary>The list could not be read.</summary>
        public const string GetRolesFailed = "Error while reading the Acutis roles for user {UserId}";

        /// <summary>One role could not be read.</summary>
        public const string GetRoleByIdFailed = "Error while reading Acutis role {Id}";

        /// <summary>The add failed with an exception.</summary>
        public const string SaveRoleFailed = "Error while adding an Acutis role by user {UserId}";

        /// <summary>The update failed with an exception.</summary>
        public const string UpdateRoleFailed = "Error while updating Acutis role {Id} by user {UserId}";

        /// <summary>The delete failed with an exception.</summary>
        public const string DeleteRoleFailed = "Error while deleting Acutis role {Id} by user {UserId}";
    }
}
