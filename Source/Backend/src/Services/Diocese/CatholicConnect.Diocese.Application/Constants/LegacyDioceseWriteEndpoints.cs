namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The legacy write endpoints ("{Controller}/{Action}", the keys of LegacyDioceseEndpoints.All) whose body the Diocese API checks before it
    /// forwards the call (LegacyWriteGuard).
    /// </summary>
    public static class LegacyDioceseWriteEndpoints
    {
        /// <summary>Adds a school group (JSON body SaveSchoolGroupRequest).</summary>
        public const string InsertSchoolGroup = "SchoolGroup/InsertSchoolGroup";

        /// <summary>Updates a school group (JSON body SaveSchoolGroupRequest).</summary>
        public const string UpdateSchoolGroup = "SchoolGroup/UpdateSchoolGroup";

        /// <summary>Reads the school groups of the diocese (used for the duplicate name check).</summary>
        public const string SchoolGroupList = "SchoolGroup/GetSchoolGroupListPage";

        /// <summary>Adds a file with its details, or updates the details (multipart body FileSave plus the form file).</summary>
        public const string SaveFile = "FileLibrary/SaveFile";

        /// <summary>Adds or updates a training event with its sessions (JSON body EventSave).</summary>
        public const string SaveTrainingEvent = "Training/SaveEvent";

        /// <summary>Registers staff members for a training event (JSON body RegisterUsers).</summary>
        public const string RegisterUsers = "Training/RegisterUsers";

        /// <summary>Saves one person's certification years (JSON body UpdateCertificationPeriodsRequest).</summary>
        public const string UpdateCertificationPeriods = "CertificationPeriods/UpdateCertificationPeriodsList";
    }
}
