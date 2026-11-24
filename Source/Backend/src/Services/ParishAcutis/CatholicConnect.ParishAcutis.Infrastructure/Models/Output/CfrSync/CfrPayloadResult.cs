namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.CfrSync
{
    /// <summary>
    /// The result of building the CFR payload of one source row: the payload when it is ready, and the notes (a value cut to the CFR limit) or the reason it is not.
    /// </summary>
    /// <typeparam name="TPayload">The payload type: CfrDioceseUpsertDTO, CfrParishUpsertDTO or CfrUserUpsertDTO.</typeparam>
    public class CfrPayloadResult<TPayload>
        where TPayload : class
    {
        /// <summary>
        /// Gets or sets the state of the payload.
        /// </summary>
        public CfrPayloadStatus Status { get; set; } = CfrPayloadStatus.Ready;

        /// <summary>
        /// Gets or sets the payload; null unless the status is Ready.
        /// </summary>
        public TPayload? Payload { get; set; }

        /// <summary>
        /// Gets or sets the notes of a ready payload (the values that were cut), or the reason of a skipped or invalid one, or null.
        /// </summary>
        public string? Message { get; set; }
    }
}
