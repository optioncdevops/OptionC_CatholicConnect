namespace CatholicConnect.Parish.Infrastructure.Models.Input.SupportData
{
    /// <summary>
    /// The node of the Data Acquisition tree every request names: 1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation,
    /// 6 Blogs and Forums Category, 7 Blogs and Forums Tag (SupportDataNode). The narrowest base of the support-data input DTOs. The parish is never
    /// part of the request (it is the signed-in user's parish).
    /// </summary>
    public class SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the node: 1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs and Forums Category, 7 Blogs and Forums Tag.
        /// </summary>
        public int SupportDataId { get; set; }
    }

    /// <summary>
    /// The key of one row of a node: the node and the row identifier. Bound from the query string of GetSupportDataById and DeleteSupportData.
    /// </summary>
    public class SupportDataKeyDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the row identifier (the lookup table Id, or dbo.Role.Id for a role).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add a row to a node: the name and, for a program, its study level. The audit columns are never part of the request.
    /// Bound from the JSON body of SupportDataController.SaveSupportData.
    /// </summary>
    public class SupportDataDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the name of the row.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the study level of a program (Parish.StudyLevel.Id of the parish); ignored for the other nodes.
        /// </summary>
        public int? StudyLevelId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a row of a node: the values of the add DTO plus the row identifier. Bound from the JSON body of
    /// SupportDataController.UpdateSupportData.
    /// </summary>
    public class SupportDataUpdateDTO: SupportDataDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of a Data Acquisition list: the node, paging, search (prefix of the name), sort (name or, for programs, studyLevel) and, for the Program
    /// node, an optional study level filter. Bound from the query string of SupportDataController.GetSupportData.
    /// </summary>
    public class SupportDataQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the node: 1 Song Category, 2 User Role, 3 Study Level, 4 Program, 5 Occupation, 6 Blogs and Forums Category, 7 Blogs and Forums Tag.
        /// </summary>
        public int SupportDataId { get; set; }

        /// <summary>
        /// Gets or sets the study level the programs are listed for, or null for all; ignored for the other nodes.
        /// </summary>
        public int? StudyLevelId { get; set; }
    }
}
