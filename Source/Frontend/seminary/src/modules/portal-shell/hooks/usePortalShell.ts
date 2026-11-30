import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { portalShellService } from '../services/portalShellService'
import type { SignInAnswer } from '../types/PortalShell.types'

/** Query keys of the portal frame; the seminary and the person are part of each key, so a switch never shows the other one's data. */
export const portalShellKeys = {
  seminaries: (userId: string) => ['portal-shell', 'seminaries', userId] as const,
  accounts: ['portal-shell', 'accounts'] as const,
  notifications: (userId: string, seminaryId: number) => ['portal-shell', 'notifications', userId, seminaryId] as const,
}

export function useMySeminaries() {
  const userId = useSession((state) => state.user?.id) ?? ''
  return useQuery({ queryKey: portalShellKeys.seminaries(userId), queryFn: () => portalShellService.mySeminaries(), select: (result) => result.data, enabled: userId !== '' })
}

export const usePrototypeAccounts = () => useQuery({ queryKey: portalShellKeys.accounts, queryFn: () => portalShellService.prototypeAccounts(), select: (result) => result.data })

export function useNotifications() {
  const userId = useSession((state) => state.user?.id) ?? ''
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  // The bell asks again every 15 seconds, so a notification written by an action on another page (an admission) shows without a reload.
  return useQuery({ queryKey: portalShellKeys.notifications(userId, seminaryId), queryFn: () => portalShellService.notifications(), select: (result) => result.data, enabled: seminaryId > 0, refetchInterval: 15000 })
}

/** Starts a new session (another seminary, or another person through "View As"): the session is replaced and every cached answer is dropped. */
function useStartSession<TInput>(call: (input: TInput) => Promise<{ data: SignInAnswer; statusCode: number; statusMessage: string }>) {
  const client = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: call,
    onSuccess: (result) => {
      login(result.data.token, result.data.user, [], result.data.menu)
      client.removeQueries()
    },
  })
}

export const useChooseSeminary = () => useStartSession((seminaryId: number) => portalShellService.chooseSeminary(seminaryId))

export const useViewAs = () => useStartSession((key: string) => portalShellService.viewAs(key))

export function useMarkNotificationRead() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number | null) => (id === null ? portalShellService.markAllRead() : portalShellService.markRead(id)),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: ['portal-shell', 'notifications'] }) },
  })
}
