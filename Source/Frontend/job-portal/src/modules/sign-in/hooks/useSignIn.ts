import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { signInService } from '../services/signInService'
import type { AccountSession, ChooseAccountInput, ForgotPasswordInput, LaunchOutcome, LaunchSignInInput, PasswordSignInInput, PasswordSignInOutcome, ResetPasswordInput } from '../types/SignIn.types'

/** Query keys of the sign-in flow. The token is part of the key, so a new session (a launch, a chosen account) reads its own data. */
export const signInKeys = {
  all: ['sign-in'] as const,
  session: (token: string | null) => [...signInKeys.all, 'session', token] as const,
  accounts: (token: string | null) => [...signInKeys.all, 'accounts', token] as const,
}

/** Signs in with the one-time code of a CFR launch. */
export const useLaunchSignIn = () =>
  useMutation({ mutationFn: (input: LaunchSignInInput): Promise<ApiResult<LaunchOutcome>> => signInService.launch(input) })

/** The mutations that carry a password or a reset token are dropped from the cache as soon as the page that ran them is gone (`gcTime` 0). */
const SECRET_MUTATION_GC_TIME = 0

/** Signs in with the e-mail and the password (JP0b); nothing of it goes into a query key. */
export const usePasswordSignIn = () =>
  useMutation({ mutationFn: (input: PasswordSignInInput): Promise<ApiResult<PasswordSignInOutcome>> => signInService.signIn(input), gcTime: SECRET_MUTATION_GC_TIME })

/** Asks for a reset link; the page shows the API's neutral message. */
export const useForgotPassword = () =>
  useMutation({ mutationFn: (input: ForgotPasswordInput): Promise<ApiResult<unknown>> => signInService.forgotPassword(input) })

/** Sets the new password with the one-time token of the mail link. */
export const useResetPassword = () =>
  useMutation({ mutationFn: (input: ResetPasswordInput): Promise<ApiResult<unknown>> => signInService.resetPassword(input), gcTime: SECRET_MUTATION_GC_TIME })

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
