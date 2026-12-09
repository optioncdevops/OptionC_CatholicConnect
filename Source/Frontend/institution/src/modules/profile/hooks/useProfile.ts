import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput, ProfileInput } from '../types/Profile.types'

/** Query keys of the profile module. */
export const profileKeys = {
  details: ['profile', 'details'] as const,
}

/** The signed-in user's own details (`Profile/GetProfile`). */
export const useProfileDetails = () =>
  useQuery({ queryKey: profileKeys.details, queryFn: () => profileService.details(), select: (result) => result.data })

/** Saves the names of the signed-in user and reloads the details. */
export const useUpdateProfile = () => {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: ProfileInput): Promise<ApiResult<null>> => profileService.update(input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: profileKeys.details }),
  })
}

/** Changes the signed-in user's password; the message of the answer is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
