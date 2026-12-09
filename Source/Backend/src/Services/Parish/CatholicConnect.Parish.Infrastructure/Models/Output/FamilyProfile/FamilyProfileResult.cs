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

        /// <summary>Gets or sets the state, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country, or null.</summary>
        public string? CountryName { get; set; }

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
    public class FamilyProfileMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship with the Head of Family.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is the Head of Family.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the signed-in member.</summary>
        public bool IsSelf { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the e-mail of the signed-in member, or null for another member.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number of the signed-in member, or null for another member.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the date of birth of the signed-in member, or null for another member.</summary>
        public DateTime? DateOfBirth { get; set; }
    }
}
