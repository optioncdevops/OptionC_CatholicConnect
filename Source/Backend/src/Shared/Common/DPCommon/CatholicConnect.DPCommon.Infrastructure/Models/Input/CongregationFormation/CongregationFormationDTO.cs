namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationFormation
{
    /// <summary>
    /// Query of the Formation tab of the Congregation Details page: the presence, the shared paging, search (prefix of the first or last name) and sort (name, kind, stage,
    /// since, entryDate, firstProfessionDate, perpetualProfessionDate), and the optional current-stage filter. Bound from the query string of
    /// {Men|Women}CongregationFormationController.GetFormation.
    /// </summary>
    public class CongregationFormationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose members in formation are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the current-stage filter (dbo.FormationStage.Id), or null for every stage.</summary>
        public int? FormationStageId { get; set; }
    }
}
