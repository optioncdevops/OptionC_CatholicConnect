import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput } from '../types/Profile.types'

/** Query keys of the profile module. */
export const profileKeys = {
  details: ['profile', 'details'] as const,
  photo: ['profile', 'photo'] as const,
}

/** The signed-in user's own details (`Authentication/GetProfile`). */
export const useProfileDetails = () =>
  useQuery({ queryKey: profileKeys.details, queryFn: () => profileService.details(), select: (result) => result.data })

/** The user's own photo file, fetched only when the details say there is one; the page turns it into an object URL. */
export const useProfilePhoto = (hasPhoto: boolean | undefined) =>
  useQuery({ queryKey: profileKeys.photo, queryFn: () => profileService.photo(), enabled: hasPhoto === true, retry: false })

/** Changes the signed-in user's password; the answer's message is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
