import { useMutation } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput } from '../types/Profile.types'

/** Changes the signed-in user's password; the answer's message is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
