import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { portalShellService } from '../services/portalShellService'
import { toPortalSessionUser } from '../utils/portalShellUtils'

/** Query keys of the portal frame; the person is part of each key. */
export const portalShellKeys = {
  seminaries: (userId: string) => ['portal-shell', 'seminaries', userId] as const,
}

export function useMySeminaries() {
  const userId = useSession((state) => state.user?.id) ?? ''
  return useQuery({ queryKey: portalShellKeys.seminaries(userId), queryFn: () => portalShellService.mySeminaries(), select: (result) => result.data, enabled: userId !== '' })
}

/** Opens another seminary: the session is replaced and every cached answer is dropped. */
export function useChooseSeminary() {
  const client = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: (seminaryId: number) => portalShellService.chooseSeminary(seminaryId),
    onSuccess: (result) => {
      login(result.data.token, toPortalSessionUser(result.data.user), [], result.data.menu)
      client.removeQueries()
    },
  })
}
