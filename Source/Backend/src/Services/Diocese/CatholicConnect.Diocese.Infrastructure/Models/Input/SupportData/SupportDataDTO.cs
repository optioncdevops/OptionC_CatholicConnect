namespace CatholicConnect.Diocese.Infrastructure.Models.Input.SupportData
{
    /// <summary>
    /// The Data Acquisition list a request is about: the narrowest base of the Data Acquisition input DTOs. The diocese is never part of the request (it is the
    /// signed-in user's diocese, UserContextData.DioceseId).
    /// </summary>
    public class SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the list: 1 User Role, 2 Designation, 3 Education Level, 4 Program, 5 Ministries Role (see SupportDataNode).
        /// </summary>
        public int SupportDataId { get; set; }
    }

    /// <summary>
    /// The key of one row of a Data Acquisition list. Bound from the query string of SupportDataController.GetSupportDataById and DeleteSupportData.
    /// </summary>
    public class SupportDataKeyDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row (dbo.Role.Id for the User Role list).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add a role of the diocese (only the User Role list can be written). Bound from the JSON body of SupportDataController.SaveSupportData.
    /// </summary>
    public class SupportDataDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the name of the row (required; trimmed, at most SupportDataLimits.RoleNameMaxLength characters for a role or SupportDataLimits.GeneralListNameMaxLength for another list; unique in its list).
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to rename a role of the diocese. Bound from the JSON body of SupportDataController.UpdateSupportData.
    /// </summary>
    public class SupportDataUpdateDTO: SupportDataDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the role to rename.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the list of one Data Acquisition list: the list, with the shared paging, sort and search columns. Bound from the query string of SupportDataController.GetSupportData.
    /// </summary>
    public class SupportDataQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the list to read (1 to 5).
        /// </summary>
        public int SupportDataId { get; set; }
    }
}
