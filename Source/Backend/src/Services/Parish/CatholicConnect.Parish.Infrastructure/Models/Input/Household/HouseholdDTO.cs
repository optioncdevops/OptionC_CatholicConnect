namespace CatholicConnect.Parish.Infrastructure.Models.Input.Household
{
    /// <summary>
    /// The columns the add and the edit form of a household share: the name and the household's own address (independent of the families' addresses).
    /// The parish and the user who saves come from the token.
    /// </summary>
    public class HouseholdBaseDTO: IPhysicalAddressDTO
    {
        /// <summary>
        /// Gets or sets the household name (required).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the street address (required).
        /// </summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city (required).
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the state (dbo.State.Id); required when the country has states.
        /// </summary>
        public int? StateId { get; set; }

        /// <summary>
        /// Gets or sets the zip code (required; the United States format for that country).
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country (dbo.Country.Id, required).
        /// </summary>
        public int CountryId { get; set; }
    }

    /// <summary>
    /// Input DTO of the add form of a household: the shared columns, the families (live families of the parish in no household, at least one) and the Head of
    /// Household (an eligible member of one of those families). The code is generated. Bound from the JSON body of HouseholdController.SaveHousehold.
    /// </summary>
    public class HouseholdDTO: HouseholdBaseDTO
    {
        /// <summary>
        /// Gets or sets the families of the household (Parish.Family.Id; at least one, each once).
        /// </summary>
        public List<int> FamilyIds { get; set; } = [];

        /// <summary>
        /// Gets or sets the Head of Household (Parish.Member.Id of an eligible member of one of the families).
        /// </summary>
        public int HeadMemberId { get; set; }
    }

    /// <summary>
    /// Input DTO of the edit form of a household: the identifier and the shared columns. The families and the head change through their own actions.
    /// Bound from the JSON body of HouseholdController.UpdateHousehold.
    /// </summary>
    public class HouseholdUpdateDTO: HouseholdBaseDTO
    {
        /// <summary>
        /// Gets or sets the household (Parish.Household.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the household list: the shared paging, search (anywhere in the code, name, head, address, city and state) and sort, and an
    /// optional status filter.
    /// </summary>
    public class HouseholdQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the status the list is limited to (true active, false inactive), or null for both.
        /// </summary>
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// Query of the families that may join a household (the families picker): the shared paging, search (anywhere in the family code, name and head) and
    /// sort (always by name). Only live, active families of the parish in no household are listed.
    /// </summary>
    public class HouseholdFamilyChoiceQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the Head of Household choices: the families chosen in the add form and, for an existing household, its current families.
    /// </summary>
    public class HouseholdHeadCandidateQueryDTO
    {
        /// <summary>
        /// Gets or sets the household whose current families are included, or null for a new household.
        /// </summary>
        public int? HouseholdId { get; set; }

        /// <summary>
        /// Gets or sets the families chosen in the form (Parish.Family.Id).
        /// </summary>
        public List<int> FamilyIds { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of the Associate Family action: the household and the family that joins it. Bound from the JSON body of HouseholdController.AssociateHouseholdFamily.
    /// </summary>
    public class HouseholdFamilyDTO
    {
        /// <summary>
        /// Gets or sets the household (Parish.Household.Id).
        /// </summary>
        public int HouseholdId { get; set; }

        /// <summary>
        /// Gets or sets the family (Parish.Family.Id).
        /// </summary>
        public int FamilyId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Remove Family Association action: the household, the family and the reason (required, kept in the history). The family itself is never
    /// deleted. Bound from the JSON body of HouseholdController.RemoveHouseholdFamily.
    /// </summary>
    public class HouseholdFamilyRemoveDTO: HouseholdFamilyDTO
    {
        /// <summary>
        /// Gets or sets the reason the family leaves the household (required).
        /// </summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the Change Head Of Household action: the household and the new head (an eligible member of a current family). The family relationships do
    /// not change. Bound from the JSON body of HouseholdController.ChangeHouseholdHead.
    /// </summary>
    public class HouseholdHeadChangeDTO
    {
        /// <summary>
        /// Gets or sets the household (Parish.Household.Id).
        /// </summary>
        public int HouseholdId { get; set; }

        /// <summary>
        /// Gets or sets the new Head of Household (Parish.Member.Id).
        /// </summary>
        public int MemberId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Activate and Deactivate actions. Bound from the JSON body of HouseholdController.SetHouseholdStatus.
    /// </summary>
    public class HouseholdStatusDTO
    {
        /// <summary>
        /// Gets or sets the household (Parish.Household.Id).
        /// </summary>
        public int HouseholdId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the household becomes active (true) or inactive (false; its families stay but it is frozen).
        /// </summary>
        public bool IsActive { get; set; }
    }
}
