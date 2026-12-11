namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CfrLaunch
{
    /// <summary>
    /// What CFR answers on ArcAlerts/GetTextAlertAccess and ArcAlerts/SaveTextAlerts: whether the parish holds Arc Alerts and, on a save, whether anything changed.
    /// </summary>
    public class CfrArcAlertsResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the parish holds an active Arc Alerts product in CFR.
        /// </summary>
        public bool HasArcAlerts { get; set; }

        /// <summary>
        /// Gets or sets the outcome of a save: Updated or NoChange; empty on the read and on a refusal.
        /// </summary>
        public string Outcome { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the outcome of the text channel: Updated, NoChange or Failed; empty when it was not sent.
        /// </summary>
        public string SmsOutcome { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the outcome of the email channel: Updated, NoChange or Failed; empty when it was not sent.
        /// </summary>
        public string EmailOutcome { get; set; } = string.Empty;
    }

    /// <summary>
    /// The JSON envelope CFR wraps the Arc Alerts answer in.
    /// </summary>
    public class CfrArcAlertsEnvelopeResult
    {
        /// <summary>
        /// Gets or sets the message CFR gave (the reason of a refusal).
        /// </summary>
        public string? StatusMessage { get; set; }

        /// <summary>
        /// Gets or sets the answer, or null when CFR sent none.
        /// </summary>
        public CfrArcAlertsResult? ResultData { get; set; }
    }

    /// <summary>
    /// The result of one Arc Alerts call to CFR as the Parish service sees it.
    /// </summary>
    public class CfrArcAlertsCallResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether CFR accepted the call (a 2xx answer).
        /// </summary>
        public bool Succeeded { get; set; }

        /// <summary>
        /// Gets or sets the message CFR gave, or an empty text.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the answer CFR sent, or null.
        /// </summary>
        public CfrArcAlertsResult? Data { get; set; }
    }
}
