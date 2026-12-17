import { useQueries, useQuery } from '@tanstack/react-query'
import { shiftIsoDate } from '@app/utilities/dateFormat'
import { dashboardContentService } from '../services/dashboardContentService'
import { currentNews, liturgyOfToday, upcomingCelebrations } from '../utils/dashboardContentUtils'
import { DASHBOARD_FILTERS, DASHBOARD_LIMITS } from '../validators/Dashboard.validator'
import { useParishMoment } from './useParishMoment'

/** Query keys of the dashboard's own content blocks; the events and liturgy keys hold the day, so a new day reads again. */
export const dashboardContentKeys = {
  events: (today: string) => ['dashboard', 'events', today] as const,
  news: ['dashboard', 'news'] as const,
  pastorMessage: ['dashboard', 'pastor-message'] as const,
  liturgy: (today: string) => ['dashboard', 'liturgy', today] as const,
  calendar: (today: string) => ['dashboard', 'calendar', today] as const,
  announcements: ['dashboard', 'announcements'] as const,
  nextMassRequest: (today: string) => ['dashboard', 'next-mass-request', today] as const,
  ministries: ['dashboard', 'ministries'] as const,
  announcement: (id: number) => ['dashboard', 'announcement', id] as const,
}

const ONE_MINUTE = 60_000

/** The next published events, nearest first (the first page of the events grid with the Upcoming filter). A role without the Events page does not call the API. */
export const useDashboardEvents = (enabled: boolean) => {
  const { today } = useParishMoment()
  return useQuery({
    queryKey: dashboardContentKeys.events(today),
    queryFn: () => dashboardContentService.events({ pageNumber: 1, pageSize: DASHBOARD_LIMITS.events, sortBy: DASHBOARD_FILTERS.eventSort, sortDescending: false, status: DASHBOARD_FILTERS.published, when: DASHBOARD_FILTERS.upcoming, source: DASHBOARD_FILTERS.sourceAll }),
    select: (result) => result.data.items,
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })
}

/** The latest published news the role may see, expired items dropped (the grid keeps them for a role that manages news). A role without the News page does not call the API. */
export const useDashboardNews = (enabled: boolean) =>
  useQuery({
    queryKey: dashboardContentKeys.news,
    queryFn: () => dashboardContentService.news({ pageNumber: 1, pageSize: DASHBOARD_LIMITS.newsRequested, sortBy: DASHBOARD_FILTERS.newsSort, sortDescending: true, status: DASHBOARD_FILTERS.published, source: DASHBOARD_FILTERS.sourceAll }),
    select: (result) => currentNews(result.data.items, DASHBOARD_LIMITS.news),
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })

/** The pastor message of the parish. A role without the Pastor Message page does not call the API. */
export const useDashboardPastorMessage = (enabled: boolean) =>
  useQuery({
    queryKey: dashboardContentKeys.pastorMessage,
    queryFn: () => dashboardContentService.pastorMessage(),
    select: (result) => result.data,
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })

/**
 * The liturgy calendar for today and the days ahead: one request that feeds the day's celebration, the Gospel, the Mass readings and the upcoming special days, so they can never disagree.
 * A role without the Liturgy Calendar page does not call the API.
 */
export const useDashboardLiturgy = (enabled: boolean) => {
  const { today } = useParishMoment()
  const toDate = shiftIsoDate(today, 0, DASHBOARD_LIMITS.liturgyDays)
  return useQuery({
    queryKey: dashboardContentKeys.liturgy(today),
    queryFn: () => dashboardContentService.liturgy({ fromDate: today, toDate }),
    select: (result) => ({ today: liturgyOfToday(result.data, today), upcoming: upcomingCelebrations(result.data, today, DASHBOARD_LIMITS.celebrations) }),
    enabled,
    staleTime: ONE_MINUTE * 10,
    retry: false,
  })
}

/**
 * The parish calendar for today and the next days: the feast days and the parish events for a role that holds the Parish Calendar page but not the Events or Liturgy Calendar pages (a Member).
 * A role without the Parish Calendar page does not call the API.
 */
export const useDashboardCalendar = (enabled: boolean) => {
  const { today } = useParishMoment()
  const toDate = shiftIsoDate(today, 0, DASHBOARD_LIMITS.calendarDays)
  return useQuery({
    queryKey: dashboardContentKeys.calendar(today),
    queryFn: () => dashboardContentService.calendar(today, toDate),
    select: (result) => result.data,
    enabled,
    staleTime: ONE_MINUTE * 10,
    retry: false,
  })
}

/** The newest current announcements the user may see, then the text of each (one request per announcement, at most `DASHBOARD_LIMITS.announcements`). A role without the Announcements page does not call the API. */
export const useDashboardAnnouncements = (enabled: boolean) => {
  const list = useQuery({
    queryKey: dashboardContentKeys.announcements,
    queryFn: () => dashboardContentService.announcements({ pageNumber: 1, pageSize: DASHBOARD_LIMITS.announcements, sortBy: 'dateFrom', sortDescending: true }),
    select: (result) => result.data.items,
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })
  const texts = useQueries({
    queries: (list.data ?? []).map((row) => ({
      queryKey: dashboardContentKeys.announcement(row.id),
      queryFn: () => dashboardContentService.announcement(row.id),
      select: (result: { data: { content: string } }) => result.data.content,
      staleTime: ONE_MINUTE,
      retry: false,
    })),
  })
  return { rows: list.data ?? [], texts: texts.map((text) => text.data ?? ''), isLoading: list.isLoading, error: list.error }
}

/** The next approved Mass request of the user (today or later, nearest first). A role without the Mass Requests page does not call the API. */
export const useDashboardNextMassRequest = (enabled: boolean) => {
  const { today } = useParishMoment()
  return useQuery({
    queryKey: dashboardContentKeys.nextMassRequest(today),
    queryFn: () => dashboardContentService.massRequests({ pageNumber: 1, pageSize: 1, status: 2, fromDate: today, sortBy: 'firstChoiceDate', sortDescending: false }),
    select: (result) => result.data.items[0],
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })
}

/** The ministries of the user. A role without the My Ministries page does not call the API. */
export const useDashboardMinistries = (enabled: boolean) =>
  useQuery({
    queryKey: dashboardContentKeys.ministries,
    queryFn: () => dashboardContentService.ministries(),
    select: (result) => result.data.filter((ministry) => ministry.isActive),
    enabled,
    staleTime: ONE_MINUTE,
    retry: false,
  })
