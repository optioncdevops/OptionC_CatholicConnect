namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Which parishes a notification of the diocese is sent to (Diocese.ParishNotification.Scope, script 146). The numbers are stored and never change.
    /// </summary>
    public enum ParishNotificationScope: byte
    {
        /// <summary>Every live parish of the diocese.</summary>
        EveryParish = 1,

        /// <summary>The live parishes of one vicariate of the diocese.</summary>
        Vicariate = 2,

        /// <summary>The parishes chosen on the form.</summary>
        ChosenParishes = 3
    }
}
