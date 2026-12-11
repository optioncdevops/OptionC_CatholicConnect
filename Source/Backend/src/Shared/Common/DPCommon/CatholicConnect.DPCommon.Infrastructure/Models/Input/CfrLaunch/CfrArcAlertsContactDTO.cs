namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CfrLaunch
{
    /// <summary>
    /// What the Parish service sends to CFR ArcAlerts/SaveContact: the parish and the person (both this product's own ids, as synced to CFR) and the new mobile
    /// number and / or sign-in e-mail for Arc Alerts.
    /// </summary>
    public class CfrArcAlertsContactDTO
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
        /// Gets or sets the person's sign-in e-mail before the change; Arc Alerts finds the person by it when the CFR user does not match.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the person's mobile number before the change; Arc Alerts finds the person by its digits when neither the CFR user nor the e-mail match.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the new mobile number; null leaves it as it is.
        /// </summary>
        public string? NewPhone { get; set; }

        /// <summary>
        /// Gets or sets the new sign-in e-mail; null leaves it as it is.
        /// </summary>
        public string? NewEmail { get; set; }
    }
}