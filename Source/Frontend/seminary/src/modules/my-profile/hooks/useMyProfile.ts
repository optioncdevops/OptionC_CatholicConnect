import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { myProfileService } from '../services/myProfileService'
import type { MyProfileInput } from '../types/MyProfile.types'

export const myProfileKeys = {
  profile: (userId: string) => ['my-profile', userId] as const,
}

export function useMyProfile() {
  const userId = useSession((state) => state.user?.id) ?? ''
  return useQuery({ queryKey: myProfileKeys.profile(userId), queryFn: () => myProfileService.get(), select: (result) => result.data })
}

export function useSaveMyProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MyProfileInput) => myProfileService.save(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: ['my-profile'] }) },
  })
}

export const useChangePassword = () => useMutation({ mutationFn: (currentPassword: string) => myProfileService.changePassword(currentPassword) })
