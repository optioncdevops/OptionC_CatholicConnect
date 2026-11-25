import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { authenticationService } from '../services/authenticationService'
import type { ForgotPasswordInput, ResetPasswordInput } from '../types/Authentication.types'

/** Asks for a reset link; the page shows the neutral message of the API. */
export const useForgotPassword = () =>
  useMutation({ mutationFn: (input: ForgotPasswordInput): Promise<ApiResult<null>> => authenticationService.forgot(input) })

/** Sets the new password with the one-time token; the page shows the message of the API. */
export const useResetPassword = () =>
  useMutation({ mutationFn: (input: ResetPasswordInput): Promise<ApiResult<null>> => authenticationService.reset(input) })
