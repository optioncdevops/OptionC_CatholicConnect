/** The revenue of the Confirmed bookings in one currency. */
export interface DashboardRevenue {
  currencyCode: string
  amount: number
}

/** One upcoming event of the dashboard; the dates are in the time zone of the event (ISO text without an offset). */
export interface DashboardEvent {
  id: number
  name: string
  startsAt: string
  endsAt: string
  locationName: string
  attendeeCount: number
}

/** The income of the events in one currency: the donations and the cash sponsorships. */
export interface DashboardIncome {
  currencyCode: string
  donationAmount: number
  sponsorAmount: number
}

/** One pending checklist task of the dashboard widget; `dueDate` is the API's date text or null. */
export interface DashboardTask {
  id: number
  eventId: number
  eventName: string
  title: string
  dueDate: string | null
  isImportant: boolean
  isOverdue: boolean
}

/** The figures of the Event dashboard of the signed-in user's parish (`Dashboard/GetDashboard`). */
export interface DashboardData {
  totalEvents: number
  ongoingEvents: number
  upcomingEvents: number
  pastEvents: number
  totalAttendees: number
  confirmedBookings: number
  pendingBookings: number
  pendingTasks: number
  overdueTasks: number
  totalSpeakers: number
  totalSponsors: number
  revenue: DashboardRevenue[]
  nextEvents: DashboardEvent[]
  income: DashboardIncome[]
  tasks: DashboardTask[]
}
