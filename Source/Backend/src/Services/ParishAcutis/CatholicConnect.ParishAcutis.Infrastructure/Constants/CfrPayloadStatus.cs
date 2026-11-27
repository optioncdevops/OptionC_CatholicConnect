namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The state of a payload built for CFR from a source row (CfrPayloadResult).
    /// </summary>
    public enum CfrPayloadStatus
    {
        /// <summary>The payload is valid and can be sent (a note may say that a value was cut).</summary>
        Ready = 1,

        /// <summary>The row is left out on purpose: data CFR needs is missing (an administrator without an e-mail, a name or a readable password).</summary>
        Skipped = 2,

        /// <summary>The payload is refused before any call: CFR would answer 400 VALIDATION_FAILED for it.</summary>
        Invalid = 3
    }
}
