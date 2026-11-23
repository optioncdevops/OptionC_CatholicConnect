import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { signInService } from '../services/signInService'
import type { LaunchCredential, LaunchOutcome, SelectOrganizationInput, SignInInput, SignInOutcome } from '../types/SignIn.types'

/** Signs in with e-mail and password. */
export const useSignIn = () =>
  useMutation({ mutationFn: (input: SignInInput): Promise<ApiResult<SignInOutcome>> => signInService.signIn(input) })

/** Signs in with the one-time code of a CFR launch or the hand-over token of the other app. */
export const useLaunchSignIn = () =>
  useMutation({ mutationFn: (credential: LaunchCredential): Promise<ApiResult<LaunchOutcome>> => signInService.launch(credential) })

/** Chooses the organisation of an Admin who works in several. */
export const useSelectOrganization = () =>
  useMutation({ mutationFn: (input: SelectOrganizationInput): Promise<ApiResult<SignInOutcome>> => signInService.selectOrganization(input) })
