import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { householdService } from '../services/householdService'
import type {
  HouseholdFamilyInput, HouseholdFamilyRemoveInput, HouseholdHeadCandidateQuery, HouseholdHeadChangeInput, HouseholdInput, HouseholdQuery, HouseholdStatusInput,
  HouseholdUpdateInput,
} from '../types/Household.types'

/** Query keys of the Households module: one place, so a mutation invalidates the lists, the details and the choices. */
export const householdKeys = {
  all: ['households'] as const,
  list: (query: HouseholdQuery) => ['households', 'list', query] as const,
  detail: (id: number) => ['households', 'detail', id] as const,
  options: ['households', 'options'] as const,
  familyChoices: (query: PageQuery) => ['households', 'family-choices', query] as const,
  headCandidates: (query: HouseholdHeadCandidateQuery) => ['households', 'head-candidates', query] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useHouseholdList = (query: HouseholdQuery) =>
  useQuery({ queryKey: householdKeys.list(query), queryFn: () => householdService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A household with its families, members and history, read every time the page opens (never from a cache). */
export const useHousehold = (id: number | undefined) =>
  useQuery({ queryKey: householdKeys.detail(id ?? 0), queryFn: () => householdService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the household form: read when the form opens and kept. */
export const useHouseholdOptions = () =>
  useQuery({ queryKey: householdKeys.options, queryFn: () => householdService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** One page of the families that may join a household (the picker's server search); off until `query` is given. */
export const useHouseholdFamilyChoices = (query: PageQuery | undefined) =>
  useQuery({ queryKey: householdKeys.familyChoices(query ?? { pageNumber: 1, pageSize: 1 }), queryFn: () => householdService.familyChoices(query ?? { pageNumber: 1, pageSize: 1 }), select: (result) => result.data, enabled: query !== undefined, placeholderData: keepPreviousData })

/** The members who may become Head of Household; off until there is a family or a household (eligibility depends on today's date, so never kept). */
export const useHouseholdHeadCandidates = (query: HouseholdHeadCandidateQuery) =>
  useQuery({ queryKey: householdKeys.headCandidates(query), queryFn: () => householdService.headCandidates(query), select: (result) => result.data, enabled: query.familyIds.length > 0 || query.householdId !== undefined, gcTime: 0 })

/** Every write refetches the households and the families (a family's household shows on the Family Profile). */
function useHouseholdMutation<TInput, TData>(write: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: write,
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: householdKeys.all })
      void client.invalidateQueries({ queryKey: ['family-profile'] })
    },
  })
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast. */
export const useCreateHousehold = () => useHouseholdMutation((input: HouseholdInput) => householdService.create(input))

/** An update answers with the `ApiResult` for the page's toast. */
export const useUpdateHousehold = () => useHouseholdMutation((input: HouseholdUpdateInput) => householdService.update(input))

/** A delete answers with the `ApiResult` for the page's toast. */
export const useDeleteHousehold = () => useHouseholdMutation((id: number) => householdService.remove(id))

/** Associate Family answers with the `ApiResult` for the page's toast. */
export const useAssociateHouseholdFamily = () => useHouseholdMutation((input: HouseholdFamilyInput) => householdService.associateFamily(input))

/** Remove Family Association answers with the `ApiResult` for the page's toast. */
export const useRemoveHouseholdFamily = () => useHouseholdMutation((input: HouseholdFamilyRemoveInput) => householdService.removeFamily(input))

/** Change Head Of Household answers with the `ApiResult` for the page's toast. */
export const useChangeHouseholdHead = () => useHouseholdMutation((input: HouseholdHeadChangeInput) => householdService.changeHead(input))

/** Activate and Deactivate answer with the `ApiResult` for the page's toast. */
export const useSetHouseholdStatus = () => useHouseholdMutation((input: HouseholdStatusInput) => householdService.setStatus(input))
