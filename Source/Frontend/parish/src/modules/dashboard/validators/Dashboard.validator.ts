/** How much of each content block the dashboard shows. The dashboard has no form: these are display limits, kept here with the rest of the module's constants (F-17). */
export const DASHBOARD_LIMITS = Object.freeze({
  /** The upcoming events listed. */
  events: 5,
  /** The latest news items listed, and how many the request asks for so that expired ones can be dropped and the list still fills. */
  news: 4,
  newsRequested: 12,
  /** The characters of the pastor message shown before Read More. */
  pastorPreview: 260,
  /** The characters of the Gospel field shown in the compact preview before Read Full Gospel. */
  gospelPreview: 240,
  /** The days of the liturgy calendar read ahead (today and the following days; the API answers at most 62). */
  liturgyDays: 30,
  /** The upcoming special days listed. */
  celebrations: 4,
  /** The announcements listed and the characters of each text shown. */
  announcements: 4,
  announcementPreview: 180,
  /** The days of the parish calendar read ahead for a role without the Events or Liturgy Calendar pages (the API answers at most 62 days). */
  calendarDays: 60,
} as const)

/** The status "Published", the "Upcoming" filter and the source "All" of the events and news grids (the values of those modules' own constants; the API is authoritative). */
export const DASHBOARD_FILTERS = Object.freeze({ published: 2, upcoming: 1, sourceAll: 0, eventSort: 'startDate', newsSort: 'newsDate' } as const)

/** The menu routes the content blocks read, so a block is shown only when the role's menu holds the page (the API checks the right again). */
export const DASHBOARD_CONTENT_PATHS = Object.freeze({ events: '/events', news: '/news', pastorMessage: '/pastor-message', liturgy: '/liturgy-calendar', parishCalendar: '/parish-calendar', announcements: '/announcements', massRequests: '/mass-requests', massSchedule: '/mass-schedule', ministries: '/ministry-groups', dailyReadings: '/daily-readings' } as const)

/** The accent hex the Catholic Content widget takes for its links and marks, light and dark (the theme's violet; the widget accepts a hex only). */
export const DASHBOARD_WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)
