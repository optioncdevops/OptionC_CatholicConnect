import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { signInService } from '../services/signInService'
import type { SelectOrganizationInput, SignInInput, SignInOutcome } from '../types/SignIn.types'

/** Signs in with e-mail and password. */
export const useSignIn = () =>
  useMutation({ mutationFn: (input: SignInInput): Promise<ApiResult<SignInOutcome>> => signInService.signIn(input) })

/** Chooses the organisation of an Admin who works in several. */
export const useSelectOrganization = () =>
  useMutation({ mutationFn: (input: SelectOrganizationInput): Promise<ApiResult<SignInOutcome>> => signInService.selectOrganization(input) })
