namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CfrLaunch
{
    /// <summary>
    /// What the Parish service sends to CFR ArcAlerts/SaveAlertPreferences: the parish and the person (both this product's own ids, as synced to CFR) and the
    /// SMS and Email choices.
    /// </summary>
    public class CfrArcAlertsPreferencesDTO
    {
        /// <summary>
        /// Gets or sets the parish (the id this product synced to CFR with Parishes/UpsertParish).
        /// </summary>
        public int ProductParishId { get; set; }

        /// <summary>
        /// Gets or sets the user (the externalUserId this product synced to CFR).
        /// </summary>
        public int ProductUserId { get; set; }

        /// <summary>
        /// Gets or sets the sign-in e-mail, used by CFR when the user id is not linked.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether text alerts are on; null leaves them as they are.
        /// </summary>
        public bool? SmsOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether email alerts are on; null leaves them as they are.
        /// </summary>
        public bool? EmailOn { get; set; }
    }
}
