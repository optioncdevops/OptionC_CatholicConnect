import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { ministryMemberService } from '../services/ministryMemberService'
import type { MinistryKind, MinistryMemberInput, MinistryMemberUpdateInput, MinistryPersonQuery } from '../types/Ministry.types'
import { ministryKeys } from './useMinistries'

/** Query keys of the members and of the person picker, per page. */
export const ministryMemberKeys = {
  all: (kind: MinistryKind) => ['ministry-members', kind] as const,
  list: (kind: MinistryKind, ministryId: number) => ['ministry-members', kind, 'list', ministryId] as const,
  detail: (kind: MinistryKind, id: number) => ['ministry-members', kind, 'detail', id] as const,
  people: (kind: MinistryKind, query: MinistryPersonQuery) => ['ministry-members', kind, 'people', query] as const,
}

/** The members of one ministry (a bounded list: the active first). */
export const useMinistryMembers = (kind: MinistryKind, ministryId: number) =>
  useQuery({ queryKey: ministryMemberKeys.list(kind, ministryId), queryFn: () => ministryMemberService.list(kind, ministryId), select: (result) => result.data })

/** One member for the edit dialog, read from the API every time the dialog opens. */
export const useMinistryMember = (kind: MinistryKind, id: number | undefined) =>
  useQuery({ queryKey: ministryMemberKeys.detail(kind, id ?? 0), queryFn: () => ministryMemberService.get(kind, id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The query used while no member type is chosen (the hook is then disabled). */
const NO_SEARCH: MinistryPersonQuery = { personType: 0, pageNumber: 1, pageSize: 1 }

/** One page of the people of the chosen type; only when a type is chosen; the previous results stay while the next search runs. */
export const useMinistryPeopleSearch = (kind: MinistryKind, query: MinistryPersonQuery | undefined) =>
  useQuery({
    queryKey: ministryMemberKeys.people(kind, query ?? NO_SEARCH),
    queryFn: () => ministryMemberService.searchPeople(kind, query ?? NO_SEARCH),
    select: (result) => result.data,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
  })

/** After a member change the members and the grid of the page (active counts, directors) refetch. */
const useRefreshAfterMemberChange = (kind: MinistryKind) => {
  const client = useQueryClient()
  return () => {
    void client.invalidateQueries({ queryKey: ministryMemberKeys.all(kind) })
    void client.invalidateQueries({ queryKey: [...ministryKeys.all(kind), 'list'] })
  }
}

/** An add answers with the `ApiResult` for the dialog's toast. */
export function useCreateMinistryMember(kind: MinistryKind) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (input: MinistryMemberInput): Promise<ApiResult<number>> => ministryMemberService.create(kind, input), onSuccess: refresh })
}

/** An update answers with the `ApiResult` for the dialog's toast. */
export function useUpdateMinistryMember(kind: MinistryKind) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (input: MinistryMemberUpdateInput): Promise<ApiResult<null>> => ministryMemberService.update(kind, input), onSuccess: refresh })
}

/** A removal answers with the `ApiResult` for the card's toast. */
export function useDeleteMinistryMember(kind: MinistryKind) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => ministryMemberService.remove(kind, id), onSuccess: refresh })
}
