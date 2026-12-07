using CatholicConnect.Event.Infrastructure.Models.Output.Dashboard;

namespace CatholicConnect.Event.Application.Services.Dashboard
{
    /// <summary>
    /// The rights behind the dashboard (defect D58): the Home page shows figures of other pages, so a role sees a figure only when it has at least a Read right on a page that owns it.
    /// Events: the Events page; Orders: the page that holds the orders (Registration Form); Attendees: Attendees; Finance: Budgets, Donations or In-Kind Gifts (the Money pages);
    /// Tasks: Checklist; Speakers and Sponsors: their own pages. A part without the right is emptied here (the API never sends it), and the Access flags tell the page to hide it.
    /// </summary>
    public static class DashboardAccessFilter
    {
        /// <summary>The pages that own the event counts, the event schedule and the event cards.</summary>
        public static readonly EventFeature[] EventsFeatures = [EventFeature.Events];

        /// <summary>The pages that own the booking counts.</summary>
        public static readonly EventFeature[] OrdersFeatures = [EventFeature.RegistrationForm];

        /// <summary>The pages that own the attendee count.</summary>
        public static readonly EventFeature[] AttendeesFeatures = [EventFeature.Attendees];

        /// <summary>The Money pages: any one of them opens the finance figures.</summary>
        public static readonly EventFeature[] FinanceFeatures = [EventFeature.Budgets, EventFeature.Donations, EventFeature.InKindGifts];

        /// <summary>The pages that own the checklist figures and the urgent tasks.</summary>
        public static readonly EventFeature[] TasksFeatures = [EventFeature.Checklist];

        /// <summary>The pages that own the speaker count.</summary>
        public static readonly EventFeature[] SpeakersFeatures = [EventFeature.Speakers];

        /// <summary>The pages that own the sponsor count.</summary>
        public static readonly EventFeature[] SponsorsFeatures = [EventFeature.Sponsors];

        /// <summary>
        /// Tells whether the signed-in role has at least a Read right on one of the pages.
        /// </summary>
        /// <param name="repository">The authentication repository that answers a right per page.</param>
        /// <param name="features">The pages; one Read or Read/Write right is enough.</param>
        /// <returns>True when the role may read one of them.</returns>
        public static async Task<bool> CanReadAsync(IAuthenticationRepository repository, EventFeature[] features)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(features);
            foreach (var feature in features)
            {
                var right = (AccessRight)await repository.GetAccessRightAsync((int)feature);
                if (right is AccessRight.ReadWrite or AccessRight.ReadOnly)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads which parts of the dashboard the signed-in role may see.
        /// </summary>
        /// <param name="repository">The authentication repository that answers a right per page.</param>
        /// <returns>The flags of the parts.</returns>
        public static async Task<DashboardAccessResult> GetAccessAsync(IAuthenticationRepository repository)
        {
            return new DashboardAccessResult
            {
                Events = await CanReadAsync(repository, EventsFeatures),
                Orders = await CanReadAsync(repository, OrdersFeatures),
                Attendees = await CanReadAsync(repository, AttendeesFeatures),
                Finance = await CanReadAsync(repository, FinanceFeatures),
                Tasks = await CanReadAsync(repository, TasksFeatures),
                Speakers = await CanReadAsync(repository, SpeakersFeatures),
                Sponsors = await CanReadAsync(repository, SponsorsFeatures)
            };
        }

        /// <summary>
        /// Empties every part of the dashboard that the role may not see and stores the flags on it.
        /// </summary>
        /// <param name="data">The dashboard figures as the repository read them; changed in place.</param>
        /// <param name="access">The parts the role may see.</param>
        public static void Apply(DashboardResult data, DashboardAccessResult access)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(access);
            data.Access = access;
            if (!access.Events)
            {
                data.TotalEvents = 0;
                data.OngoingEvents = 0;
                data.UpcomingEvents = 0;
                data.PastEvents = 0;
                data.NextEvents.Clear();
                data.Cards.Clear();
            }

            if (!access.Orders)
            {
                data.ConfirmedBookings = 0;
                data.PendingBookings = 0;
            }

            if (!access.Attendees)
            {
                data.TotalAttendees = 0;
            }

            if (!access.Finance)
            {
                data.Revenue.Clear();
                data.Income.Clear();
                foreach (var card in data.Cards)
                {
                    card.CollectedAmount = 0;
                    card.TargetAmount = null;
                }
            }

            if (!access.Tasks)
            {
                data.PendingTasks = 0;
                data.OverdueTasks = 0;
                data.Tasks.Clear();
            }

            if (!access.Speakers)
            {
                data.TotalSpeakers = 0;
                data.Cards.ForEach(card => card.Speakers.Clear());
            }

            if (!access.Sponsors)
            {
                data.TotalSponsors = 0;
                data.Cards.ForEach(card => card.Sponsors.Clear());
            }
        }
    }
}
