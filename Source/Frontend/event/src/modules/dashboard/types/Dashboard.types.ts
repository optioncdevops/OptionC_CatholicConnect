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

/** A sponsor or a speaker shown under an event card; `logoFileName` is the stored file name (null = no logo or photo). */
export interface DashboardCardPerson {
  eventId: number
  id: number
  name: string
  logoFileName: string | null
}

/** A sponsor of a card: `sponsorshipType` 1 is a Title Sponsor, 2 an Associate Sponsor. */
export interface DashboardCardSponsor extends DashboardCardPerson {
  sponsorshipType: number
}

/** A speaker of a card with the e-mail address. */
export interface DashboardCardSpeaker extends DashboardCardPerson {
  email: string
}

/** One event card of the dashboard (the legacy Ongoing Events and Upcoming Events columns): `phase` is `Ongoing` or `Upcoming`, the dates are in the time zone of the event. */
export interface DashboardCard {
  id: number
  name: string
  phase: string
  startsAt: string
  endsAt: string
  locationName: string
  eventTypeName: string
  isFundRaising: boolean
  targetAmount: number | null
  collectedAmount: number
  currencyCode: string
  coverImageId: number | null
  checklistTotal: number
  checklistDone: number
  sponsors: DashboardCardSponsor[]
  speakers: DashboardCardSpeaker[]
}

/** Which parts of the dashboard the signed-in role may see (`access` of `Dashboard/GetDashboard`). */
export interface DashboardAccess {
  events: boolean
  orders: boolean
  attendees: boolean
  finance: boolean
  tasks: boolean
  speakers: boolean
  sponsors: boolean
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
  cards: DashboardCard[]
  /** The parts of the dashboard the role may see; the API sends the other parts as zeros and empty lists (rights of the Events, Orders, Attendees, Money, Checklist, Speakers and Sponsors pages). */
  access: DashboardAccess
}

/** The month filter of the dashboard (`Dashboard/GetDashboard?year=&month=`): both set shows the events that start in that month, an empty object shows every event. */
export interface DashboardFilter {
  year?: number
  month?: number
}

/** The period chosen in the header: a preset (`all`, `this`, `last`, `next`, `custom`) and, for `custom`, the year and month as text. It lives in the address. */
export interface DashboardPeriod {
  period: string
  year: string
  month: string
}

/** The Finance card row of one currency: bookings, donations and cash sponsorships with their total. */
export interface DashboardFinanceRow {
  currencyCode: string
  bookings: number
  donations: number
  sponsorships: number
  total: number
}
