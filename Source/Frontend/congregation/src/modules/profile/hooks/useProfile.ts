import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput } from '../types/Profile.types'

/** Query keys of the profile module. */
export const profileKeys = {
  details: ['profile', 'details'] as const,
}

/** The signed-in user's own details (`CongregationAuthentication/GetProfile`). */
export const useProfileDetails = () =>
  useQuery({ queryKey: profileKeys.details, queryFn: () => profileService.details(), select: (result) => result.data })

/** Changes the signed-in user's password; the message of the answer is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
