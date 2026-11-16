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
  revenue: DashboardRevenue[]
  nextEvents: DashboardEvent[]
}
