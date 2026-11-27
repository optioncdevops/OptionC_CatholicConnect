import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { passwordResetService } from '../services/passwordResetService'
import type { ForgotPasswordInput, ResetPasswordInput } from '../types/PasswordReset.types'

/** Asks for a reset link; the page shows the API's neutral message. */
export const useForgotPassword = () =>
  useMutation({ mutationFn: (input: ForgotPasswordInput): Promise<ApiResult<null>> => passwordResetService.forgot(input) })

/** Sets the new password with the one-time token; the page shows the API's message. */
export const useResetPassword = () =>
  useMutation({ mutationFn: (input: ResetPasswordInput): Promise<ApiResult<null>> => passwordResetService.reset(input) })

/** Checks the token of the mail link once when the reset page opens (no retry, no refetch: the token is single use). */
export const useValidateResetToken = (token: string) =>
  useQuery({ queryKey: ['password-reset', 'validate', token], queryFn: () => passwordResetService.validateToken(token), enabled: token !== '', retry: false, staleTime: Infinity, refetchOnWindowFocus: false })
