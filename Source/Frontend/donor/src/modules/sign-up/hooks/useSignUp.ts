import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { signUpService } from '../services/signUpService'
import type { CheckEmailAnswer, CheckEmailInput, SignUpInput } from '../types/SignUp.types'

/** The query keys of the sign-up. */
export const signUpKeys = {
  all: ['sign-up'] as const,
  organizations: () => [...signUpKeys.all, 'organizations'] as const,
}

/** The organisations open for sign-up. */
export const useSignUpOrganizations = () =>
  useQuery({ queryKey: signUpKeys.organizations(), queryFn: signUpService.organizations, select: (result) => result.data })

/** Checks the e-mail against the chosen organisation. */
export const useCheckEmail = () =>
  useMutation({ mutationFn: (input: CheckEmailInput): Promise<ApiResult<CheckEmailAnswer>> => signUpService.checkEmail(input) })

/** Signs up as a Donor of the organisation. */
export const useSignUp = () =>
  useMutation({ mutationFn: (input: SignUpInput): Promise<ApiResult<null>> => signUpService.signUp(input) })
