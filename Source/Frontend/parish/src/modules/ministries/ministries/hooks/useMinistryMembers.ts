import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { ministryMemberService } from '../services/ministryMemberService'
import type { MinistryKind, MinistryMemberInput, MinistryMemberQuery, MinistryMemberUpdateInput, MinistryPersonQuery } from '../types/Ministry.types'
import { ministryKeys } from './useMinistries'

/** Query keys of the members and of the person picker, per page; the Groups reads of an office bearer (P64) carry `viaGroups`. */
export const ministryMemberKeys = {
  all: (kind: MinistryKind) => ['ministry-members', kind] as const,
  list: (kind: MinistryKind, query: MinistryMemberQuery, viaGroups: boolean) => ['ministry-members', kind, 'list', query, viaGroups] as const,
  detail: (kind: MinistryKind, id: number, viaGroups: boolean) => ['ministry-members', kind, 'detail', id, viaGroups] as const,
  people: (kind: MinistryKind, query: MinistryPersonQuery, viaGroups: boolean) => ['ministry-members', kind, 'people', query, viaGroups] as const,
}

/** The query key of the Groups page (`modules/ministries/my-ministries`), refreshed after an office bearer's change. */
const GROUPS_KEY = ['my-ministries'] as const

/** One page of the members of one ministry (the active first by default); the previous rows stay on screen while the next page loads. */
export const useMinistryMembers = (kind: MinistryKind, query: MinistryMemberQuery, viaGroups = false) =>
  useQuery({
    queryKey: ministryMemberKeys.list(kind, query, viaGroups),
    queryFn: () => ministryMemberService.list(kind, query, viaGroups),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
  })

/** One member for the edit dialog, read from the API every time the dialog opens. */
export const useMinistryMember = (kind: MinistryKind, id: number | undefined, viaGroups = false) =>
  useQuery({
    queryKey: ministryMemberKeys.detail(kind, id ?? 0, viaGroups),
    queryFn: () => ministryMemberService.get(kind, id ?? 0, viaGroups),
    select: (result) => result.data,
    enabled: id !== undefined,
    gcTime: 0,
  })

/** The query used while no member type is chosen (the hook is then disabled). */
const NO_SEARCH: MinistryPersonQuery = { personType: 0, pageNumber: 1, pageSize: 1 }

/** One page of the people of the chosen type; only when a type is chosen; the previous results stay while the next search runs. */
export const useMinistryPeopleSearch = (kind: MinistryKind, query: MinistryPersonQuery | undefined, viaGroups = false) =>
  useQuery({
    queryKey: ministryMemberKeys.people(kind, query ?? NO_SEARCH, viaGroups),
    queryFn: () => ministryMemberService.searchPeople(kind, query ?? NO_SEARCH, viaGroups),
    select: (result) => result.data,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
  })

/** After a member change the members, the grid of the page (active counts, directors) and the Groups cards refetch. */
const useRefreshAfterMemberChange = (kind: MinistryKind) => {
  const client = useQueryClient()
  return () => {
    void client.invalidateQueries({ queryKey: ministryMemberKeys.all(kind) })
    void client.invalidateQueries({ queryKey: [...ministryKeys.all(kind), 'list'] })
    void client.invalidateQueries({ queryKey: GROUPS_KEY })
  }
}

/** An add answers with the `ApiResult` for the dialog's toast. */
export function useCreateMinistryMember(kind: MinistryKind, viaGroups = false) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (input: MinistryMemberInput): Promise<ApiResult<number>> => ministryMemberService.create(kind, input, viaGroups), onSuccess: refresh })
}

/** An update answers with the `ApiResult` for the dialog's toast. */
export function useUpdateMinistryMember(kind: MinistryKind, viaGroups = false) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (input: MinistryMemberUpdateInput): Promise<ApiResult<null>> => ministryMemberService.update(kind, input, viaGroups), onSuccess: refresh })
}

/** A removal answers with the `ApiResult` for the card's toast. */
export function useDeleteMinistryMember(kind: MinistryKind, viaGroups = false) {
  const refresh = useRefreshAfterMemberChange(kind)
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => ministryMemberService.remove(kind, id, viaGroups), onSuccess: refresh })
}
