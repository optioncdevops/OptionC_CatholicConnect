namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationParish
{
    /// <summary>
    /// The fields of the parish link dialog of the Parishes tab (decision RC13): the link kind, the start date, the agreement end (Entrusted only) and the notes. Shared by
    /// the add and the edit DTO.
    /// </summary>
    public class CongregationParishFieldsDTO
    {
        /// <summary>Gets or sets the link kind: 1 Serves In, 2 Entrusted (men only).</summary>
        public byte LinkKind { get; set; }

        /// <summary>Gets or sets the date the link started.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the last day of the agreement of an Entrusted link, or null; not before the start date.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets plain-text notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the Add Parish dialog: the presence, the parish of the diocese and the link fields. Bound from the JSON body of
    /// {Men|Women}CongregationParishController.SaveParish.
    /// </summary>
    public class CongregationParishDTO: CongregationParishFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the parish (dbo.Parish.Id) of the diocese.</summary>
        public int ParishId { get; set; }
    }

    /// <summary>
    /// Input DTO of the Edit Parish dialog: the link and its fields (the presence and the parish of a link never change). Bound from the JSON body of
    /// {Men|Women}CongregationParishController.UpdateParish.
    /// </summary>
    public class CongregationParishUpdateDTO: CongregationParishFieldsDTO
    {
        /// <summary>Gets or sets the link identifier (dbo.CongregationParish.Id).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO of the End Link dialog: the link and its end date. Bound from the JSON body of {Men|Women}CongregationParishController.EndParish.
    /// </summary>
    public class CongregationParishEndDTO
    {
        /// <summary>Gets or sets the link identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the date the link ended; not before the start date.</summary>
        public DateTime? EndedOn { get; set; }
    }

    /// <summary>
    /// Query of the Parishes tab: the presence, the shared paging, search (prefix of the parish name) and sort (parish, linkKind, startedOn, agreementValidTo, endedOn),
    /// and the optional kind and status (1 current, 2 ended) filters. Bound from the query string of {Men|Women}CongregationParishController.GetParishes.
    /// </summary>
    public class CongregationParishQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose links are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the link kind filter, or null for both.</summary>
        public byte? LinkKind { get; set; }

        /// <summary>Gets or sets the status filter (1 current, 2 ended), or null for both.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Query of the parish search of the Add Parish dialog and of the house form: the prefix of the parish name and, for the Add Parish dialog, the presence whose open
    /// links are left out. At most CongregationLimits.ParishOptionsMaxRows rows. Bound from the query string of {Men|Women}CongregationParishController.GetParishOptions.
    /// </summary>
    public class CongregationParishOptionQueryDTO
    {
        /// <summary>Gets or sets the presence whose open links are left out, or null for every parish of the diocese (house form).</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the prefix of the parish name, or null for the first rows by name.</summary>
        public string? Search { get; set; }
    }
}
