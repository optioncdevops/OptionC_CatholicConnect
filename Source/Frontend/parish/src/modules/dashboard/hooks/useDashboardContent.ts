import { useQuery } from '@tanstack/react-query'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { dashboardContentService } from '../services/dashboardContentService'
import { currentNews, liturgyOfToday, upcomingCelebrations } from '../utils/dashboardContentUtils'
import { DASHBOARD_FILTERS, DASHBOARD_LIMITS } from '../validators/Dashboard.validator'

/** Query keys of the dashboard's own content blocks; the events and liturgy keys hold the day, so a new day reads again. */
export const dashboardContentKeys = {
  events: (today: string) => ['dashboard', 'events', today] as const,
  news: ['dashboard', 'news'] as const,
  pastorMessage: ['dashboard', 'pastor-message'] as const,
  liturgy: (today: string) => ['dashboard', 'liturgy', today] as const,
}

const ONE_MINUTE = 60_000

/** The next published events, nearest first (the first page of the events grid with the Upcoming filter). A role without the Events page does not call the API. */
export const useDashboardEvents = (enabled: boolean) => {
  const today = todayIsoDate()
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
  const today = todayIsoDate()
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
