namespace CatholicConnect.Parish.Infrastructure.Models.Output.FamilyProfile
{
    /// <summary>
    /// The Family Profile of the Member Portal (Parish.usp_FamilyProfile_Get): the family of the signed-in member and its members, read only.
    /// </summary>
    public class FamilyProfileResult
    {
        /// <summary>Gets or sets the family (result set 1).</summary>
        public FamilyProfileFamilyResult Family { get; set; } = new();

        /// <summary>Gets or sets the live, not archived members, the head first (result set 2).</summary>
        public List<FamilyProfileMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// The family part of the Family Profile (Parish.usp_FamilyProfile_Get result set 1).
    /// </summary>
    public class FamilyProfileFamilyResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family reference number (the code).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the registered parish.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese of the parish, or null.</summary>
        public string? DioceseName { get; set; }

        /// <summary>Gets or sets the mission parish, or null.</summary>
        public string? MissionParishName { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state identifier, or null (the Edit Family Info dialog, script 860).</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country identifier (the Edit Family Info dialog, script 860).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets a value indicating whether the mailing address is the physical one (the mailing columns are then null).</summary>
        public bool IsMailingSameAsPhysical { get; set; }

        /// <summary>Gets or sets the first mailing address line, or null.</summary>
        public string? MailingAddressLine1 { get; set; }

        /// <summary>Gets or sets the second mailing address line, or null.</summary>
        public string? MailingAddressLine2 { get; set; }

        /// <summary>Gets or sets the mailing city, or null.</summary>
        public string? MailingCity { get; set; }

        /// <summary>Gets or sets the mailing state identifier, or null.</summary>
        public int? MailingStateId { get; set; }

        /// <summary>Gets or sets the mailing state, or null.</summary>
        public string? MailingStateName { get; set; }

        /// <summary>Gets or sets the mailing zip code, or null.</summary>
        public string? MailingZipCode { get; set; }

        /// <summary>Gets or sets the mailing country identifier, or null.</summary>
        public int? MailingCountryId { get; set; }

        /// <summary>Gets or sets the mailing country, or null.</summary>
        public string? MailingCountryName { get; set; }

        /// <summary>Gets or sets the family home phone.</summary>
        public string HomePhone { get; set; } = string.Empty;

        /// <summary>Gets or sets the family e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the registration date.</summary>
        public DateTime RegisteredOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the Head of Family, or null.</summary>
        public int? HeadMemberId { get; set; }

        /// <summary>Gets or sets the name of the Head of Family ("Last, First"), or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the signed-in member.</summary>
        public int OwnMemberId { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in member is the Head of Family.</summary>
        public bool IsOwnHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in member may edit the family's contact and addresses: the Head of Family while General
        /// Settings allows it (AllowFamilyHeadUpdate, script 860).</summary>
        public bool CanEditFamily { get; set; }

        /// <summary>Gets or sets the reference of the household the family belongs to, or null when it belongs to none (script 852, owner decision F20).</summary>
        public string? HouseholdCode { get; set; }

        /// <summary>Gets or sets the name of the household, or null.</summary>
        public string? HouseholdName { get; set; }

        /// <summary>Gets or sets the name of the Head of Household ("Last, First"), or null when the household has no valid head.</summary>
        public string? HouseholdHeadName { get; set; }
    }

    /// <summary>
    /// One member of the Family Profile (Parish.usp_FamilyProfile_Get result set 2). The e-mail, mobile and date of birth are filled for the signed-in member
    /// only (owner decision F16); the procedure leaves them null for every other member.
    /// </summary>
    public class FamilyProfileMemberResult: MemberProfileFamilyMemberResult
    {
        /// <summary>Gets or sets the e-mail of the signed-in member, or null for another member.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number of the signed-in member, or null for another member.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the date of birth of the signed-in member, or null for another member.</summary>
        public DateTime? DateOfBirth { get; set; }
    }

    /// <summary>
    /// The outcome row of Parish.usp_FamilyProfile_Update (script 860).
    /// </summary>
    public class FamilyProfileSaveResult
    {
        /// <summary>Gets or sets the result: a FamilyProfileSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_FamilyProfile_Update (script 860, the e-mail rule of -5 by 861).
    /// </summary>
    public enum FamilyProfileSaveStatus
    {
        /// <summary>The family was updated.</summary>
        Done = 1,

        /// <summary>The account is not linked to a live, not archived member of the parish.</summary>
        NoMember = 0,

        /// <summary>General Settings does not allow the Head of Family to update the family (AllowFamilyHeadUpdate off).</summary>
        NotAllowed = -1,

        /// <summary>The signed-in member is not the Head of Family.</summary>
        NotHead = -2,

        /// <summary>A state is not one of its country.</summary>
        StateNotInCountry = -3,

        /// <summary>A country with states was given without a state.</summary>
        StateRequired = -4,

        /// <summary>The e-mail may not be used: it belongs to another family (any parish) or is the sign-in e-mail of another user (script 861). One result for
        /// both, so the answer does not tell which.</summary>
        EmailNotAllowed = -5
    }
}
