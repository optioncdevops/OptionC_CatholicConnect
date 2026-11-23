namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Formation
{
    /// <summary>
    /// A row of Formation/GetFormation (Congregation.usp_Formation_Manage ActionId 1): the Diocese formation row plus the diocese.
    /// </summary>
    public class FormationListResult: CongregationFormationListResult
    {
        /// <summary>Gets or sets the diocese of the member's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }
}
