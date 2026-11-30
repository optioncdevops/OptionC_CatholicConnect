import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { archivedStaffService } from '../services/archivedStaffService'
import type { ArchivedStaffQuery } from '../types/ArchivedMember.types'

/** Query keys of the staff tab of Archive Users: one place, so a restore invalidates the archived and the staff lists. The list key holds the whole query. */
export const archivedStaffKeys = {
  all: ['archived-staff'] as const,
  list: (query: ArchivedStaffQuery) => ['archived-staff', 'list', query] as const,
}

/** One page of the staff grid; the previous rows stay on screen while the next page loads. */
export const useArchivedStaffList = (query: ArchivedStaffQuery) =>
  useQuery({ queryKey: archivedStaffKeys.list(query), queryFn: () => archivedStaffService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A restore answers with the `ApiResult` for the page's toast; the archived and staff lists refetch (the staff member moved back). */
export function useRestoreStaff() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => archivedStaffService.restore(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: archivedStaffKeys.all })
      void client.invalidateQueries({ queryKey: ['staff'] })
    },
  })
}
