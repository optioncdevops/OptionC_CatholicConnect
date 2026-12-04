namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of the staff dashboard of a parish: the summary figures, the revenue per currency, the next events, the income per currency, the most urgent tasks and the event cards.
    /// The summary columns are mapped by Dapper from the first result set of Event.usp_Dashboard_Get; the lists come from the second to the eighth result sets.
    /// </summary>
    public class DashboardResult
    {
        /// <summary>
        /// Gets or sets the number of events of the parish that are not deleted.
        /// </summary>
        public int TotalEvents { get; set; }

        /// <summary>
        /// Gets or sets the number of events that have started and not ended.
        /// </summary>
        public int OngoingEvents { get; set; }

        /// <summary>
        /// Gets or sets the number of events that have not started.
        /// </summary>
        public int UpcomingEvents { get; set; }

        /// <summary>
        /// Gets or sets the number of events that have ended.
        /// </summary>
        public int PastEvents { get; set; }

        /// <summary>
        /// Gets or sets the number of attendees of all the events of the parish.
        /// </summary>
        public int TotalAttendees { get; set; }

        /// <summary>
        /// Gets or sets the number of Confirmed bookings.
        /// </summary>
        public int ConfirmedBookings { get; set; }

        /// <summary>
        /// Gets or sets the number of bookings that wait for payment.
        /// </summary>
        public int PendingBookings { get; set; }

        /// <summary>
        /// Gets or sets the number of checklist tasks that are not completed.
        /// </summary>
        public int PendingTasks { get; set; }

        /// <summary>
        /// Gets or sets the number of checklist tasks that are not completed and past their due date.
        /// </summary>
        public int OverdueTasks { get; set; }

        /// <summary>
        /// Gets or sets the number of speakers of the events of the parish that are not deleted.
        /// </summary>
        public int TotalSpeakers { get; set; }

        /// <summary>
        /// Gets or sets the number of sponsors of the events of the parish that are not deleted.
        /// </summary>
        public int TotalSponsors { get; set; }

        /// <summary>
        /// Gets or sets the revenue of the Confirmed bookings, one row per currency.
        /// </summary>
        public List<DashboardRevenueResult> Revenue { get; set; } = [];

        /// <summary>
        /// Gets or sets the next events that have not ended, by start date (at most five).
        /// </summary>
        public List<DashboardEventResult> NextEvents { get; set; } = [];

        /// <summary>
        /// Gets or sets the income of the events (donations and cash sponsorships), one row per currency.
        /// </summary>
        public List<DashboardIncomeResult> Income { get; set; } = [];

        /// <summary>
        /// Gets or sets the pending checklist tasks that are the most urgent, overdue first (at most ten).
        /// </summary>
        public List<DashboardTaskResult> Tasks { get; set; } = [];

        /// <summary>
        /// Gets or sets the event cards: at most five ongoing events, then at most five upcoming events (by Phase), each with its sponsors and speakers.
        /// </summary>
        public List<DashboardCardResult> Cards { get; set; } = [];

        /// <summary>
        /// Gets or sets the parts of the dashboard the signed-in role may see (the rest is emptied by the service). Not read from SQL.
        /// </summary>
        public DashboardAccessResult Access { get; set; } = new();
    }
}
