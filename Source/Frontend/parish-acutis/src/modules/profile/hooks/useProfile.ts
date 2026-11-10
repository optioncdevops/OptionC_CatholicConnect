import { useMutation, useQuery } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { profileService } from '../services/profileService'
import type { ChangePasswordInput } from '../types/Profile.types'

/** Query keys of the profile module. */
export const profileKeys = {
  session: ['profile', 'session'] as const,
}

/** The signed-in user and roles as the API knows them now (`Authentication/GetSession`). */
export const useProfileSession = () =>
  useQuery({ queryKey: profileKeys.session, queryFn: () => profileService.session(), select: (result) => result.data })

/** Changes the signed-in user's password; the answer's message is shown in the toast. */
export const useChangePassword = () =>
  useMutation({ mutationFn: (input: ChangePasswordInput): Promise<ApiResult<null>> => profileService.changePassword(input) })
