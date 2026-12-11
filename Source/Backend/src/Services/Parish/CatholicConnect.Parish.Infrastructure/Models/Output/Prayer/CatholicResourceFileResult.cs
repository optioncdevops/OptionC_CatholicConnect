namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of setting or clearing the file of a resource (Parish.usp_CatholicResource_Manage ActionId 4 and 5): the id in Result (0 when the row is not the parish's) and the
    /// file the row named before the change, which the service deletes.
    /// </summary>
    public class CatholicResourceFileResult: ContentSaveResult
    {
        /// <summary>Gets or sets the stored name of the file the row named before the change, empty when it had none.</summary>
        public string PreviousStoredFileName { get; set; } = string.Empty;
    }
}
