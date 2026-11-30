import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { archivedMemberService } from '../services/archivedMemberService'
import type { ArchivedMemberQuery } from '../types/ArchivedMember.types'

/** Query keys of the Archived Users module: one place, so a restore invalidates the archived and the member lists. The list key holds the whole query. */
export const archivedMemberKeys = {
  all: ['archived-members'] as const,
  list: (query: ArchivedMemberQuery) => ['archived-members', 'list', query] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useArchivedMemberList = (query: ArchivedMemberQuery) =>
  useQuery({ queryKey: archivedMemberKeys.list(query), queryFn: () => archivedMemberService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A restore answers with the `ApiResult` for the page's toast; the archived, member and family lists refetch (the member moved back). */
export function useRestoreMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => archivedMemberService.restore(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: archivedMemberKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
      void client.invalidateQueries({ queryKey: ['families'] })
    },
  })
}
