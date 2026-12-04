import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useParticipantSession } from '@modules/participant-session'
import { accountService } from '../services/accountService'
import type { ChangePasswordInput, CountryQuery, SignInAnswer, SignInInput, SignUpInput, StateQuery, VerifyEmailInput } from '../types/Account.types'
import { toSessionUser } from '../utils/accountUtils'

/** Query keys of the account module. */
export const accountKeys = {
  profile: ['account', 'profile'] as const,
  captcha: ['account', 'captcha'] as const,
  countries: (query: CountryQuery) => ['account', 'countries', query] as const,
  states: (query: StateQuery) => ['account', 'states', query] as const,
}

/** A new image captcha for the sign-up form; never cached or reused (an image works once), so a refetch is the Refresh Image button. */
export const useCaptcha = () =>
  useQuery({ queryKey: accountKeys.captcha, queryFn: () => accountService.captcha(), select: (result) => result.data, staleTime: 0, gcTime: 0, retry: false, refetchOnWindowFocus: false, refetchOnReconnect: false })

/** The profile of the signed-in participant; only while signed in. */
export const useProfile = () => {
  const token = useParticipantSession((s) => s.token)
  return useQuery({ queryKey: accountKeys.profile, queryFn: () => accountService.profile(), select: (result) => result.data, enabled: token !== null })
}

/** The countries that match the typed text (the Country select); the previous page stays while the next one loads. */
export const useCountries = (query: CountryQuery) =>
  useQuery({ queryKey: accountKeys.countries(query), queryFn: () => accountService.countries(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The states of the chosen country that match the typed text; no country, no call. */
export const useStates = (query: StateQuery) =>
  useQuery({ queryKey: accountKeys.states(query), queryFn: () => accountService.states(query), select: (result) => result.data.items, enabled: query.countryId > 0, placeholderData: keepPreviousData })

/** Signs in: the answer's token and participant become the session. */
export function useSignIn() {
  const login = useParticipantSession((s) => s.login)
  return useMutation({
    mutationFn: (input: SignInInput): Promise<ApiResult<SignInAnswer>> => accountService.signIn(input),
    onSuccess: (result) => { login(result.data.token, toSessionUser(result.data.participant)) },
  })
}

/** Signs up: answers with the `ApiResult` for the toast; no session is made, the participant signs in next (security review M3). */
export const useSignUp = () => useMutation({ mutationFn: (input: SignUpInput): Promise<ApiResult<null>> => accountService.signUp(input) })

/** Changes the password; answers with the `ApiResult` for the toast. */
export const useChangePassword = () => useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => accountService.changePassword(input) })

/** Mails a new verification code; answers with the `ApiResult` for the toast. */
export const useSendCode = () => useMutation({ mutationFn: (): Promise<ApiResult<null>> => accountService.sendCode() })

/** Verifies the e-mail address; the session marks it verified. */
export function useVerifyEmail() {
  const markVerified = useParticipantSession((s) => s.markVerified)
  return useMutation({
    mutationFn: (input: VerifyEmailInput): Promise<ApiResult<null>> => accountService.verifyEmail(input),
    onSuccess: () => { markVerified() },
  })
}
