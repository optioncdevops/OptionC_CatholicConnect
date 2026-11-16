namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Output model of the staff dashboard of a parish: the summary figures, the revenue per currency and the next events.
    /// The summary columns are mapped by Dapper from the first result set of Event.usp_Dashboard_Get; the two lists come from the second and third result sets.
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
        /// Gets or sets the revenue of the Confirmed bookings, one row per currency.
        /// </summary>
        public List<DashboardRevenueResult> Revenue { get; set; } = [];

        /// <summary>
        /// Gets or sets the next events that have not ended, by start date (at most five).
        /// </summary>
        public List<DashboardEventResult> NextEvents { get; set; } = [];
    }
}
