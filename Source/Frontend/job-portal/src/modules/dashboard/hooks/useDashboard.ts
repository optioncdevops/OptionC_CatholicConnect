import { useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { dashboardService } from '../services/dashboardService'
import { JOBS_FOR_YOU_QUERY } from '../utils/dashboardUtils'
import { DASHBOARD_LIMITS } from '../validators/Dashboard.validator'

/**
 * Query keys of the dashboard. The account key holds the token (a chosen account reads its own data); the figures carry the account id, so a later sign-in in
 * the same browser never shows the earlier account's figures (the Donor lesson).
 */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  account: (token: string | null) => [...dashboardKeys.all, 'account', token] as const,
  poster: (accountId: string) => [...dashboardKeys.all, 'poster', accountId] as const,
  seeker: (accountId: string) => [...dashboardKeys.all, 'seeker', accountId] as const,
  jobsForYou: (accountId: string) => [...dashboardKeys.all, 'jobs-for-you', accountId, JOBS_FOR_YOU_QUERY] as const,
}

/** The account id of the session ('' when signed out). */
const useAccountId = () => useSession((state) => state.user?.id ?? '')

/** The signed-in account (role and place). */
export const useDashboardAccount = () => {
  const token = useSession((state) => state.token)
  return useQuery({ queryKey: dashboardKeys.account(token), queryFn: dashboardService.account, select: (result) => result.data, enabled: token !== null })
}

/** The poster's dashboard; idle unless `enabled` (a poster). */
export const usePosterDashboard = (enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: dashboardKeys.poster(accountId),
    queryFn: dashboardService.poster,
    select: (result) => result.data,
    enabled: enabled && accountId !== '',
    staleTime: DASHBOARD_LIMITS.staleTimeMs,
  })
}

/** The seeker's dashboard; idle unless `enabled` (a Job Seeker). */
export const useSeekerDashboard = (enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: dashboardKeys.seeker(accountId),
    queryFn: dashboardService.seeker,
    select: (result) => result.data,
    enabled: enabled && accountId !== '',
    staleTime: DASHBOARD_LIMITS.staleTimeMs,
  })
}

/** The first five jobs of Jobs For You, read beside the seeker's dashboard; idle unless `enabled` (a Job Seeker). */
export const useDashboardJobsForYou = (enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: dashboardKeys.jobsForYou(accountId),
    queryFn: () => dashboardService.jobsForYou(JOBS_FOR_YOU_QUERY),
    select: (result) => result.data,
    enabled: enabled && accountId !== '',
    staleTime: DASHBOARD_LIMITS.staleTimeMs,
  })
}
