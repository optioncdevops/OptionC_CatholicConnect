namespace CatholicConnect.Parish.Infrastructure.Models.Output.Household
{
    /// <summary>
    /// One household of the list (Parish.usp_Household_Manage ActionId 5); the details (ActionId 4) inherit these columns.
    /// </summary>
    public class HouseholdListResult
    {
        /// <summary>Gets or sets the household identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the household reference (HH0001).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the household name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the Head of Household ("Last, First"), or null when the household has no valid head.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the number of current families.</summary>
        public int FamilyCount { get; set; }

        /// <summary>Gets or sets the number of live, not archived members of the current families.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the street address.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets a value indicating whether the household is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The household of the details page and the edit form (Parish.usp_Household_Manage ActionId 4, result set 1).
    /// </summary>
    public class HouseholdResult: HouseholdListResult
    {
        /// <summary>Gets or sets the Head of Household (Parish.Member.Id), or null.</summary>
        public int? HeadMemberId { get; set; }

        /// <summary>Gets or sets the family of the Head of Household, or null.</summary>
        public string? HeadFamilyName { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the state identifier, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country identifier.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the household was deactivated, or null while active.</summary>
        public DateTime? InactiveOn { get; set; }

        /// <summary>Gets or sets when the household was created (UTC).</summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// One family that may join a household (Parish.usp_Household_Manage ActionId 7): a live, active family of the parish in no household. The current families
    /// of the details page inherit these columns.
    /// </summary>
    public class HouseholdFamilyChoiceResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family reference (the code).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the Head of Family, or null.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets the number of live, not archived members.</summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// One current family of a household (Parish.usp_Household_Manage ActionId 4, result set 2).
    /// </summary>
    public class HouseholdFamilyResult: HouseholdFamilyChoiceResult
    {
        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the date the family joined the household.</summary>
        public DateTime StartedOn { get; set; }
    }

    /// <summary>
    /// One member who may become the Head of Household (Parish.usp_Household_Manage ActionId 8, rule F17); the members of the details page inherit these columns.
    /// </summary>
    public class HouseholdHeadCandidateResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the family of the member.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship name.</summary>
        public string RelationshipName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One member of the current families of a household (Parish.usp_Household_Manage ActionId 4, result set 3).
    /// </summary>
    public class HouseholdMemberResult: HouseholdHeadCandidateResult
    {
        /// <summary>Gets or sets a value indicating whether the member is the Head of Family.</summary>
        public bool IsFamilyHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the Head of Household.</summary>
        public bool IsHouseholdHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One period a family belonged to a household (Parish.usp_Household_Manage ActionId 4, result set 4): the Association History.
    /// </summary>
    public class HouseholdHistoryResult
    {
        /// <summary>Gets or sets the history row identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family identifier.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family reference.</summary>
        public string FamilyCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the family joined.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>Gets or sets the date the family left, or null while current.</summary>
        public DateTime? EndedOn { get; set; }

        /// <summary>Gets or sets why the family left (a HouseholdEndReason), or null while current.</summary>
        public byte? EndReason { get; set; }

        /// <summary>Gets or sets the reason typed when the family was removed, or null.</summary>
        public string? Reason { get; set; }
    }

    /// <summary>
    /// The details page of a household (Parish.usp_Household_Manage ActionId 4): the household, its current families, their members and the history.
    /// </summary>
    public class HouseholdDetailResult
    {
        /// <summary>Gets or sets the household.</summary>
        public HouseholdResult Household { get; set; } = new();

        /// <summary>Gets or sets the current families.</summary>
        public List<HouseholdFamilyResult> Families { get; set; } = [];

        /// <summary>Gets or sets the live, not archived members of the current families, the Head of Household first.</summary>
        public List<HouseholdMemberResult> Members { get; set; } = [];

        /// <summary>Gets or sets the association history, current periods first.</summary>
        public List<HouseholdHistoryResult> History { get; set; } = [];
    }

    /// <summary>
    /// The parish's country and state, the defaults of a new household form (Parish.usp_Household_Manage ActionId 6, result set 3).
    /// </summary>
    public class HouseholdSettingResult
    {
        /// <summary>Gets or sets the country of the parish.</summary>
        public int ParishCountryId { get; set; }

        /// <summary>Gets or sets the state of the parish, or null.</summary>
        public int? ParishStateId { get; set; }
    }

    /// <summary>
    /// The lists of the household form (Parish.usp_Household_Manage ActionId 6).
    /// </summary>
    public class HouseholdOptionsResult
    {
        /// <summary>Gets or sets the active countries.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the parish's country and state.</summary>
        public HouseholdSettingResult Setting { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of a household write (Parish.usp_Household_Manage ActionIds 1 to 3 and 9 to 12).
    /// </summary>
    public class HouseholdSaveResult
    {
        /// <summary>Gets or sets the result: a HouseholdSaveStatus.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the household identifier (the new one after an add), or null.</summary>
        public int? Id { get; set; }
    }

    /// <summary>
    /// The result codes of a household write.
    /// </summary>
    public enum HouseholdSaveStatus
    {
        /// <summary>The member is already the Head of Household.</summary>
        AlreadyHead = -8,

        /// <summary>The family is the family of the Head of Household: choose another head first.</summary>
        HeadFamily = -7,

        /// <summary>The household still has current families (F19).</summary>
        HasFamilies = -6,

        /// <summary>The household is inactive and frozen (F18).</summary>
        Inactive = -5,

        /// <summary>The country has states and none was chosen.</summary>
        StateRequired = -4,

        /// <summary>The state is not a state of the country.</summary>
        StateNotInCountry = -3,

        /// <summary>The member is not an eligible member of a family of the household (F17).</summary>
        HeadNotEligible = -2,

        /// <summary>A family is not a live family of the parish or is already in a household.</summary>
        FamilyUnavailable = -1,

        /// <summary>The household is not a live household of the parish, or the family is not in it.</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }

    /// <summary>
    /// Why a family left a household (Parish.HouseholdFamily.EndReason). The values are stored and never change.
    /// </summary>
    public enum HouseholdEndReason: byte
    {
        /// <summary>Removed by a user, with a reason.</summary>
        Removed = 1,

        /// <summary>The family was transferred to another parish.</summary>
        Transferred = 2,

        /// <summary>The family was deleted.</summary>
        FamilyDeleted = 3
    }
}
