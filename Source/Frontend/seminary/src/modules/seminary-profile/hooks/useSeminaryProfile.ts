import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { seminaryProfileService } from '../services/seminaryProfileService'
import type { SeminaryProfileInput } from '../types/SeminaryProfile.types'

export const seminaryProfileKeys = {
  profile: (seminaryId: number) => ['seminary-profile', seminaryId] as const,
}

export function useSeminaryProfile() {
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: seminaryProfileKeys.profile(seminaryId), queryFn: () => seminaryProfileService.get(), select: (result) => result.data })
}

export function useSaveSeminaryProfile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SeminaryProfileInput) => seminaryProfileService.save(input),
    onSuccess: async () => { await client.invalidateQueries({ queryKey: ['seminary-profile'] }) },
  })
}
