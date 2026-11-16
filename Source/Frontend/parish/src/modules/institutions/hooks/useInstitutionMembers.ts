import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { institutionMemberService } from '../services/institutionMemberService'
import type { InstitutionMemberInput, InstitutionMemberUpdateInput, PersonSearchQuery } from '../types/Institution.types'

/** Query keys of the office bearers and of the person picker. */
export const institutionMemberKeys = {
  all: ['institution-members'] as const,
  list: (institutionId: number) => ['institution-members', 'list', institutionId] as const,
  detail: (id: number) => ['institution-members', 'detail', id] as const,
  people: (query: PersonSearchQuery) => ['institution-members', 'people', query] as const,
}

/** The office bearers of one institution (a bounded list). */
export const useInstitutionMembers = (institutionId: number) =>
  useQuery({ queryKey: institutionMemberKeys.list(institutionId), queryFn: () => institutionMemberService.list(institutionId), select: (result) => result.data })

/** One office bearer for the edit dialog, read from the API every time the dialog opens. */
export const useInstitutionMember = (id: number | undefined) =>
  useQuery({ queryKey: institutionMemberKeys.detail(id ?? 0), queryFn: () => institutionMemberService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The query used while no member type is chosen (the hook is then disabled). */
const NO_SEARCH: PersonSearchQuery = { personType: 0, pageNumber: 1, pageSize: 1 }

/** One page of the people of the chosen type; only when a type is chosen; the previous results stay while the next search runs. */
export const usePeopleSearch = (query: PersonSearchQuery | undefined) =>
  useQuery({
    queryKey: institutionMemberKeys.people(query ?? NO_SEARCH),
    queryFn: () => institutionMemberService.searchPeople(query ?? NO_SEARCH),
    select: (result) => result.data,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
  })

/** An add answers with the `ApiResult` for the dialog's toast; the office bearers and the institution grid (active counts) refetch. */
export function useCreateInstitutionMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionMemberInput): Promise<ApiResult<number>> => institutionMemberService.create(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: institutionMemberKeys.all })
      void client.invalidateQueries({ queryKey: ['institutions', 'list'] })
    },
  })
}

/** An update answers with the `ApiResult` for the dialog's toast; the office bearers and the institution grid refetch. */
export function useUpdateInstitutionMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionMemberUpdateInput): Promise<ApiResult<null>> => institutionMemberService.update(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: institutionMemberKeys.all })
      void client.invalidateQueries({ queryKey: ['institutions', 'list'] })
    },
  })
}

/** A removal answers with the `ApiResult` for the card's toast; the office bearers and the institution grid refetch. */
export function useDeleteInstitutionMember() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => institutionMemberService.remove(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: institutionMemberKeys.all })
      void client.invalidateQueries({ queryKey: ['institutions', 'list'] })
    },
  })
}
