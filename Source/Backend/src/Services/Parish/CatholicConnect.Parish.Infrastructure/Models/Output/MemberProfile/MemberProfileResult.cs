namespace CatholicConnect.Parish.Infrastructure.Models.Output.MemberProfile
{
    /// <summary>
    /// My Profile of a member (Parish.usp_MemberProfile_Manage ActionId 1, script 885): the member linked to the signed-in account and the members of the family.
    /// </summary>
    public class MemberProfileResult
    {
        /// <summary>Gets or sets the member (result set 1).</summary>
        public MemberProfileMemberResult Member { get; set; } = new();

        /// <summary>Gets or sets the live, not archived members of the family, the head first (result set 2).</summary>
        public List<MemberProfileFamilyMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// The member part of My Profile (Parish.usp_MemberProfile_Manage ActionId 1 result set 1): the member's own details, family, parish and household.
    /// </summary>
    public class MemberProfileMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member reference number (the code), or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the prefix, or null.</summary>
        public string? PrefixName { get; set; }

        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of birth, or null.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Gets or sets the gender (0 male, 1 female), or null.</summary>
        public byte? Gender { get; set; }

        /// <summary>Gets or sets the marital status (1 single, 2 married), or null.</summary>
        public byte? MaritalStatus { get; set; }

        /// <summary>Gets or sets the blood group, or null.</summary>
        public string? BloodGroupName { get; set; }

        /// <summary>Gets or sets the ethnicity, or null.</summary>
        public string? EthnicityName { get; set; }

        /// <summary>Gets or sets the relationship with the Head of Family.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number, or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the date the member was added.</summary>
        public DateTime MemberSince { get; set; }

        /// <summary>Gets or sets the family reference number.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the registration date of the family.</summary>
        public DateTime FamilyRegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the Head of Family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the parish.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the mission parish of the family, or null.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets the reference of the household the family belongs to, or null.</summary>
        public string? HouseholdCode { get; set; }

        /// <summary>Gets or sets the name of the household, or null.</summary>
        public string? HouseholdName { get; set; }

        /// <summary>Gets or sets a value indicating whether the member may change the own mobile, e-mail and photo (General Settings AllowMemberContactUpdate).</summary>
        public bool CanEditContact { get; set; }

        /// <summary>Gets or sets a value indicating whether a photo is stored for the member.</summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// One member of the family on My Profile and the Family Profile (Parish.usp_MemberProfile_Manage ActionId 1 result set 2): the viewable columns of
    /// SacramentalRecordMemberResult with the head flag, the status and whether a photo is stored; no contact column of another member (owner decision F16).
    /// </summary>
    public class MemberProfileFamilyMemberResult: SacramentalRecordMemberResult
    {
        /// <summary>Gets or sets a value indicating whether the member is the Head of Family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets a value indicating whether a photo is stored for the member (read with MemberProfile/GetMyMemberPhoto).</summary>
        public bool HasPhoto { get; set; }
    }

    /// <summary>
    /// The outcome row of Parish.usp_MemberProfile_Manage ActionId 2 and 4: the result and, after a photo change, the file the service removes.
    /// </summary>
    public class MemberProfileSaveResult
    {
        /// <summary>Gets or sets the result: a MemberProfileSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the photo that was replaced or removed, or null.</summary>
        public string? PreviousPhotoFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_MemberProfile_Manage ActionId 2 and 4 (script 885).
    /// </summary>
    public enum MemberProfileSaveStatus
    {
        /// <summary>The member was updated.</summary>
        Done = 1,

        /// <summary>The account is not linked to a live, not archived member of the parish.</summary>
        NoMember = 0,

        /// <summary>General Settings does not allow members to update their contact (AllowMemberContactUpdate off).</summary>
        NotAllowed = -1
    }
}
