import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import type { LoginResult } from '@app/services/authService'
import { authenticationService } from '../services/authenticationService'
import type { CfrLaunchInput, ForgotPasswordInput, LaunchOutcome, SelectInstitutionInput, SetPasswordInput, SignInInput, SignInOutcome } from '../types/Authentication.types'

/** Signs in with e-mail and password; the page keeps the session or opens Choose Your Institution. */
export const useSignIn = () =>
  useMutation({ mutationFn: (input: SignInInput): Promise<ApiResult<SignInOutcome>> => authenticationService.signIn(input) })

/** Signs in with the one-time code of a CFR launch; the page keeps the session and the widget values, or opens Choose Your Institution. */
export const useCfrLaunch = () =>
  useMutation({ mutationFn: (input: CfrLaunchInput): Promise<ApiResult<LaunchOutcome>> => authenticationService.launch(input) })

/** Opens the chosen institution with the choice token. */
export const useSelectInstitution = (choiceToken: string) =>
  useMutation({ mutationFn: (input: SelectInstitutionInput): Promise<ApiResult<LoginResult>> => authenticationService.selectInstitution(choiceToken, input) })

/** Asks for a set password link; the page shows the neutral message of the API. */
export const useForgotPassword = () =>
  useMutation({ mutationFn: (input: ForgotPasswordInput): Promise<ApiResult<null>> => authenticationService.forgotPassword(input) })

/** Sets the password with the one-time token; the page shows the message of the API. */
export const useSetPassword = () =>
  useMutation({ mutationFn: (input: SetPasswordInput): Promise<ApiResult<null>> => authenticationService.setPassword(input) })
