namespace CatholicConnect.Parish.Infrastructure.Models.Output.MyHousehold
{
    /// <summary>
    /// The columns the household summary and a family of the household share (Parish.usp_MyHousehold_Manage ActionIds 1 and 2): identity, name, head and status.
    /// </summary>
    public class MyHouseholdBaseResult
    {
        /// <summary>Gets or sets the identifier (the household's in the summary, the family's in a family row).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code (HH0001 for a household, the family code for a family), or null.</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the head's name ("Last, First"): the Head of Household in the summary, the Head of Family in a family row; null when there is none.</summary>
        public string? HeadName { get; set; }

        /// <summary>Gets or sets a value indicating whether the household or family is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the date the family joined the household (the caller's family in the summary), or null.</summary>
        public DateTime? JoinedOn { get; set; }
    }

    /// <summary>
    /// The household of the signed-in member's family (Parish.usp_MyHousehold_Manage ActionId 1), shown on the Family Profile of the Member Portal.
    /// </summary>
    public class MyHouseholdResult: MyHouseholdBaseResult
    {
        /// <summary>Gets or sets the name of the Head of Household's family, or null.</summary>
        public string? HeadFamilyName { get; set; }

        /// <summary>Gets or sets the first address line.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state's name, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country's name, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the date the household was made inactive, or null.</summary>
        public DateTime? InactiveOn { get; set; }

        /// <summary>Gets or sets the number of current families of the household.</summary>
        public int FamilyCount { get; set; }

        /// <summary>Gets or sets the number of live, not archived members of those families.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the signed-in member is the Head of Household.</summary>
        public bool IsHead { get; set; }
    }

    /// <summary>
    /// One current family of the household (Parish.usp_MyHousehold_Manage ActionId 2, second result set), for the Head of Household.
    /// </summary>
    public class MyHouseholdFamilyResult: MyHouseholdBaseResult
    {
        /// <summary>Gets or sets the number of live, not archived members of the family.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the Head of Household's own family.</summary>
        public bool IsOwnFamily { get; set; }
    }

    /// <summary>
    /// One live, not archived member of a family of the household (Parish.usp_MyHousehold_Manage ActionId 2, third result set): only the name, the relationship,
    /// the head flags and the status are read.
    /// </summary>
    public class MyHouseholdMemberResult
    {
        /// <summary>Gets or sets the member's identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member's family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the member's name ("Last, First").</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Gets or sets the relationship to the Head of Family.</summary>
        public string RelationshipName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the member is the Head of Family.</summary>
        public bool IsFamilyHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is the Head of Household.</summary>
        public bool IsHouseholdHead { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The families of the household and their members (Parish.usp_MyHousehold_Manage ActionId 2); empty lists and IsHead false for a member who is not the
    /// Head of Household.
    /// </summary>
    public class MyHouseholdFamiliesResult
    {
        /// <summary>Gets or sets a value indicating whether the signed-in member is the Head of Household.</summary>
        public bool IsHead { get; set; }

        /// <summary>Gets or sets the current families of the household, the head's own first.</summary>
        public List<MyHouseholdFamilyResult> Families { get; set; } = [];

        /// <summary>Gets or sets the members of those families, by family.</summary>
        public List<MyHouseholdMemberResult> Members { get; set; } = [];
    }
}
