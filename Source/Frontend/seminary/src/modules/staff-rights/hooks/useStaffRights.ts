import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { staffRightsService } from '../services/staffRightsService'
import type { UserRightInput } from '../types/StaffRights.types'
import { toUserRightRows } from '../utils/staffRightsUtils'

/** The query keys of User Rights; the Staff tab of User Details keys the staff under the same root `staff-rights`, so a staff change refreshes the matrix. */
export const staffRightsKeys = {
  all: ['staff-rights'] as const,
  rights: (seminaryId: number) => ['staff-rights', 'rights', seminaryId] as const,
}

const useSeminaryId = () => useSession((state) => state.user?.dioceseId) ?? 0

export function useUserRights() {
  const seminaryId = useSeminaryId()
  return useQuery({ queryKey: staffRightsKeys.rights(seminaryId), queryFn: () => staffRightsService.rights(), select: (result) => toUserRightRows(result.data) })
}

export function useSaveUserRights() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (rows: UserRightInput[]) => staffRightsService.saveRights(rows), onSuccess: async () => { await client.invalidateQueries({ queryKey: staffRightsKeys.all }) } })
}
