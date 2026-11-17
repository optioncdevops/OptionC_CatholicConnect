import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { passwordService } from '../services/passwordService'
import type { ChangePasswordInput, ForgotPasswordInput, ResetPasswordInput } from '../types/Password.types'

/** Asks for a reset link; the page shows the API's neutral message. */
export const useForgotPassword = () =>
  useMutation({ mutationFn: (input: ForgotPasswordInput): Promise<ApiResult<null>> => passwordService.forgot(input) })

/** Sets the new password with the one-time token; the page shows the API's message. */
export const useResetPassword = () =>
  useMutation({ mutationFn: (input: ResetPasswordInput): Promise<ApiResult<null>> => passwordService.reset(input) })

/** Changes the password of the signed-in user; the page shows the API's message. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => passwordService.change(input) })
