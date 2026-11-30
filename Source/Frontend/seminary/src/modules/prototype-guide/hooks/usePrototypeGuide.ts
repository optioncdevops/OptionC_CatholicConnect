import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { prototypeGuideService } from '../services/prototypeGuideService'

/** Becomes the person of a step (a new session: the menu and rights are rebuilt and every cached answer is dropped). */
export function useGuideViewAs() {
  const client = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: (accountKey: string) => prototypeGuideService.viewAs(accountKey),
    onSuccess: (result) => {
      login(result.data.token, result.data.user, [], result.data.menu)
      client.removeQueries()
    },
  })
}
