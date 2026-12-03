import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { signInService } from '../services/signInService'
import type { SignInValues } from '../types/SignIn.types'
import { toSessionUser } from '../utils/signInUtils'

export const signInKeys = {
  seminaries: (userId: string) => ['sign-in', 'seminaries', userId] as const,
}

/** Signs in and keeps the session (the menu is empty until a seminary is chosen when the person is linked to two or more). */
export function useSignIn() {
  const client = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: ({ email, password }: SignInValues) => signInService.signIn(email, password),
    onSuccess: (result) => {
      client.removeQueries()
      login(result.data.token, toSessionUser(result.data.user), [], result.data.menu)
    },
  })
}

export function useSeminaryChoices() {
  const userId = useSession((state) => state.user?.id) ?? ''
  return useQuery({ queryKey: signInKeys.seminaries(userId), queryFn: () => signInService.mySeminaries(), select: (result) => result.data, enabled: userId !== '' })
}

export function useChooseSeminary() {
  const client = useQueryClient()
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: (seminaryId: number) => signInService.chooseSeminary(seminaryId),
    onSuccess: (result) => {
      client.removeQueries()
      login(result.data.token, toSessionUser(result.data.user), [], result.data.menu)
    },
  })
}
