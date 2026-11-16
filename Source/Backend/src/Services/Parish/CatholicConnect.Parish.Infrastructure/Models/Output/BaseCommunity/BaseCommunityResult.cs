namespace CatholicConnect.Parish.Infrastructure.Models.Output.BaseCommunity
{
    /// <summary>
    /// One row of the base communities grid (Parish.usp_BaseCommunity_Manage ActionId 5): the columns the list and the form share.
    /// </summary>
    public class BaseCommunityListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the area covered.</summary>
        public string AreaCovered { get; set; } = string.Empty;

        /// <summary>Gets or sets the president's name ("Last, First"), or null.</summary>
        public string? PresidentName { get; set; }

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the community is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the number of live families of the community.</summary>
        public int FamilyCount { get; set; }
    }

    /// <summary>
    /// One base community for the edit form (Parish.usp_BaseCommunity_Manage ActionId 4): the list columns, the president, the description and the member count.
    /// </summary>
    public class BaseCommunityResult: BaseCommunityListResult
    {
        /// <summary>Gets or sets the president (Parish.Member.Id), or null.</summary>
        public int? PresidentMemberId { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the number of live, not archived members of its families.</summary>
        public int MemberCount { get; set; }
    }

    /// <summary>
    /// One family of a base community (Parish.usp_BaseCommunity_Manage ActionId 6).
    /// </summary>
    public class BaseCommunityFamilyResult
    {
        /// <summary>Gets or sets the family identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the family code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the family name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the head's name ("Last, First"), empty when none.</summary>
        public string HeadName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of live, not archived members.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets a value indicating whether the family is active.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// One member of a base community (Parish.usp_BaseCommunity_Manage ActionId 7).
    /// </summary>
    public class BaseCommunityMemberResult
    {
        /// <summary>Gets or sets the member identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the member code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the family.</summary>
        public int FamilyId { get; set; }

        /// <summary>Gets or sets the family name.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Gets or sets the gender: 0 male, 1 female.</summary>
        public byte Gender { get; set; }

        /// <summary>Gets or sets the marital status: 1 Single, 2 Married, or null.</summary>
        public byte? MaritalStatus { get; set; }
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_BaseCommunity_Manage.
    /// </summary>
    public class BaseCommunitySaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a BaseCommunitySaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_BaseCommunity_Manage.
    /// </summary>
    public enum BaseCommunitySaveStatus
    {
        /// <summary>The name exists in the parish.</summary>
        Exists = -99,

        /// <summary>Live families belong to the community.</summary>
        HasFamilies = -4,

        /// <summary>The president is not the head of a live family of the community.</summary>
        PresidentInvalid = -2,

        /// <summary>Not found (the community is not a live one of the parish, or the parish is gone).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
