namespace CatholicConnect.Event.Infrastructure.Models.Output.Dashboard
{
    /// <summary>
    /// Which parts of the dashboard the signed-in role may see. The API empties a part the role has no right for (zeros and empty lists), and these flags tell the page to hide its tiles and panels.
    /// A flag is true when the role has at least a Read right for one of the pages the part belongs to.
    /// </summary>
    public class DashboardAccessResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the event counts, the event schedule and the event cards are shown (right of the Events page).
        /// </summary>
        public bool Events { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the booking counts are shown: confirmed bookings and orders awaiting payment (right of the page that holds the orders).
        /// </summary>
        public bool Orders { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the attendee count is shown (right of the Attendees page).
        /// </summary>
        public bool Attendees { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the finance figures are shown: revenue and income (a right for Budgets, Donations or In-Kind Gifts, the Money pages).
        /// </summary>
        public bool Finance { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the checklist figures and the urgent tasks are shown (right of the Checklist page).
        /// </summary>
        public bool Tasks { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the speaker count is shown (right of the Speakers page).
        /// </summary>
        public bool Speakers { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the sponsor count is shown (right of the Sponsors page).
        /// </summary>
        public bool Sponsors { get; set; }
    }
}
