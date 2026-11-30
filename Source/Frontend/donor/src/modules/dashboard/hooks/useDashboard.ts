import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { dashboardService } from '../services/dashboardService'
import type { DashboardCommitmentDeleteTarget, DashboardFailedDonationQuery } from '../types/Dashboard.types'

/**
 * The query keys of the dashboard. Every key of a user's figures carries `scope` (the signed-in user and organisation), so a later sign-in or
 * organisation switch in the same tab never shows the cached figures of the previous one (security review 2026-11-19).
 */
export const dashboardKeys = {
  all: ['dashboard'] as const,
  session: () => [...dashboardKeys.all, 'session'] as const,
  donor: (scope: string) => [...dashboardKeys.all, 'donor', scope] as const,
  admin: (scope: string) => [...dashboardKeys.all, 'admin', scope] as const,
  superAdmin: (scope: string) => [...dashboardKeys.all, 'super-admin', scope] as const,
  /** Keyed by the page path, so the bell reads the invitations again each time a page opens (not polled). */
  notifications: (scope: string, pathname: string) => [...dashboardKeys.all, 'notifications', scope, pathname] as const,
  failed: (scope: string, query: DashboardFailedDonationQuery) => [...dashboardKeys.all, 'failed', scope, query] as const,
  wishlistCount: (scope: string) => [...dashboardKeys.all, 'wishlist-count', scope] as const,
}

/** The scope of the signed-in user's figures: user and organisation of the session. */
const useDashboardScope = () => useSession((state) => `${state.user?.id ?? ''}:${String(state.user?.organizationId ?? 0)}:${String(state.user?.roleId ?? 0)}`)

/** The session read fresh from the API each time the dashboard opens (menu and rights may have changed since the sign-in). */
export const useSessionRefresh = () =>
  useQuery({ queryKey: dashboardKeys.session(), queryFn: dashboardService.session, select: (result) => result.data, staleTime: 0, refetchOnMount: 'always' })

/** The Donor dashboard, read fresh each time it opens. */
export const useDonorDashboard = () => {
  const scope = useDashboardScope()
  return useQuery({ queryKey: dashboardKeys.donor(scope), queryFn: dashboardService.donor, select: (result) => result.data, staleTime: 0, refetchOnMount: 'always' })
}

/** The Admin dashboard, read fresh each time it opens. */
export const useAdminDashboard = () => {
  const scope = useDashboardScope()
  return useQuery({ queryKey: dashboardKeys.admin(scope), queryFn: dashboardService.admin, select: (result) => result.data, staleTime: 0, refetchOnMount: 'always' })
}

/** The Super Admin counters, read fresh each time the dashboard opens. */
export const useSuperAdminDashboard = () => {
  const scope = useDashboardScope()
  return useQuery({ queryKey: dashboardKeys.superAdmin(scope), queryFn: dashboardService.superAdmin, select: (result) => result.data, staleTime: 0, refetchOnMount: 'always' })
}

/** The bell's invitations of the page `pathname`; idle unless `enabled` (a donor). The previous count of the same user stays while the next page reads it. */
export const useDashboardNotifications = (pathname: string, enabled: boolean) => {
  const scope = useDashboardScope()
  return useQuery({
    queryKey: dashboardKeys.notifications(scope, pathname),
    queryFn: dashboardService.notifications,
    select: (result) => result.data,
    enabled,
    staleTime: 0,
    placeholderData: (previous, previousQuery) => (previousQuery?.queryKey[2] === scope ? keepPreviousData(previous) : undefined),
  })
}

/** One page of the donor's failed donations (the dialog's tables and the once-per-session check); idle unless `enabled`. */
export const useDashboardFailedDonations = (query: DashboardFailedDonationQuery, enabled = true) => {
  const scope = useDashboardScope()
  return useQuery({
    queryKey: dashboardKeys.failed(scope, query),
    queryFn: () => dashboardService.failedDonations(query),
    select: (result) => result.data,
    enabled,
    placeholderData: (previous, previousQuery) => (previousQuery?.queryKey[2] === scope ? keepPreviousData(previous) : undefined),
  })
}

/** The number of events on the donor's wishlist; idle unless `enabled`. */
export const useDashboardWishlistCount = (enabled: boolean) => {
  const scope = useDashboardScope()
  return useQuery({ queryKey: dashboardKeys.wishlistCount(scope), queryFn: dashboardService.wishlistCount, select: (result) => result.data.wishlistCount, enabled })
}

/** Deletes a commitment; the dashboard and the commitment lists are read again. */
export const useDeleteDashboardCommitment = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (target: DashboardCommitmentDeleteTarget) => dashboardService.deleteCommitment(target),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: dashboardKeys.all })
      // The root key of the commitments module (`commitmentKeys.all` in modules/my-activities/commitments/hooks): My Commitments is read again too.
      await client.invalidateQueries({ queryKey: ['commitments'] })
    },
  })
}
