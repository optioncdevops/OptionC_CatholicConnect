namespace CatholicConnect.Parish.Application.Tests.Services.CommunicationCenter
{
    /// <summary>
    /// Hand-written fake of <see cref="ICfrArcAlertsClient"/>: answers what the test sets (by default a parish without Arc Alerts), records the save it received, and
    /// throws InvalidOperationException (as an unconfigured CFR does) when <see cref="Throws"/> is set.
    /// </summary>
    public sealed class FakeCfrArcAlertsClient: ICfrArcAlertsClient
    {
        /// <summary>Gets or sets the answer of the access check.</summary>
        public CfrArcAlertsCallResult Access { get; set; } = new() { Succeeded = true, Data = new CfrArcAlertsResult { HasArcAlerts = false } };

        /// <summary>Gets or sets the answer of the save (default: CFR refused a parish without Arc Alerts).</summary>
        public CfrArcAlertsCallResult Save { get; set; } = new() { Succeeded = false, Data = new CfrArcAlertsResult { HasArcAlerts = false } };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the save the fake received, or null.</summary>
        public CfrArcAlertsPreferencesDTO? ReceivedSave { get; private set; }

        /// <inheritdoc/>
        public Task<CfrArcAlertsCallResult> GetAccessAsync(int productParishId)
        {
            return Throws ? throw new InvalidOperationException("CFR is not configured.") : Task.FromResult(Access);
        }

        /// <inheritdoc/>
        public Task<CfrArcAlertsCallResult> SavePreferencesAsync(CfrArcAlertsPreferencesDTO input)
        {
            ReceivedSave = input;
            return Throws ? throw new InvalidOperationException("CFR is not configured.") : Task.FromResult(Save);
        }

        /// <summary>Gets the contact change the fake received, or null.</summary>
        public CfrArcAlertsContactDTO? ReceivedContact { get; private set; }

        /// <inheritdoc/>
        public Task<CfrArcAlertsCallResult> SaveContactAsync(CfrArcAlertsContactDTO input)
        {
            ReceivedContact = input;
            return Throws ? throw new InvalidOperationException("CFR is not configured.") : Task.FromResult(Save);
        }
    }
}
