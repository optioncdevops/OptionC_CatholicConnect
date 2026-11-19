namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// The phase of an event as Event.usp_Event_Manage computes it from the dates on the server clock (EventListResult.Phase).
    /// </summary>
    public static class EventPhase
    {
        /// <summary>The event has not started: the only phase in which it can be edited or deleted (the legacy rule).</summary>
        public const string Upcoming = "Upcoming";
    }
}
