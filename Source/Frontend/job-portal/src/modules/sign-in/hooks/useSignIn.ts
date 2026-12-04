import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { signInService } from '../services/signInService'
import type { AccountSession, ChooseAccountInput, LaunchOutcome, LaunchSignInInput } from '../types/SignIn.types'

/** Query keys of the sign-in flow. The token is part of the key, so a new session (a launch, a chosen account) reads its own data. */
export const signInKeys = {
  all: ['sign-in'] as const,
  session: (token: string | null) => [...signInKeys.all, 'session', token] as const,
  accounts: (token: string | null) => [...signInKeys.all, 'accounts', token] as const,
}

/** Signs in with the one-time code of a CFR launch. */
export const useLaunchSignIn = () =>
  useMutation({ mutationFn: (input: LaunchSignInInput): Promise<ApiResult<LaunchOutcome>> => signInService.launch(input) })

/** The account of the stored token, read once per session (when the app starts with a stored token, or after a new sign-in). */
export const useSessionAccount = () => {
  const token = useSession((state) => state.token)
  return useQuery({ queryKey: signInKeys.session(token), queryFn: signInService.getSession, select: (result) => result.data, enabled: token !== null, staleTime: Infinity })
}

/** Every account of the signed-in person. */
export const useAccounts = () => {
  const token = useSession((state) => state.token)
  return useQuery({ queryKey: signInKeys.accounts(token), queryFn: signInService.getAccounts, select: (result) => result.data, enabled: token !== null, staleTime: Infinity })
}

/** Switches the session to another account of the person. */
export const useChooseAccount = () =>
  useMutation({ mutationFn: (input: ChooseAccountInput): Promise<ApiResult<AccountSession>> => signInService.chooseAccount(input) })
