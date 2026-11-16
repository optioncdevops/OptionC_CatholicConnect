import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { supportDataService } from '../services/supportDataService'
import type { StateQuery, SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataUpdateInput } from '../types/SupportData.types'

/** Query keys of the support data module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const supportDataKeys = {
  all: ['support-data'] as const,
  list: (query: SupportDataQuery) => ['support-data', 'list', query] as const,
  row: (nodeId: SupportDataNodeId, id: number) => ['support-data', 'row', nodeId, id] as const,
  countries: (query: PageQuery) => ['support-data', 'countries', query] as const,
  states: (query: StateQuery) => ['support-data', 'states', query] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the chosen node; the previous rows stay on screen while the next page loads. */
export const useSupportDataList = (query: SupportDataQuery) =>
  useQuery({ queryKey: supportDataKeys.list(query), queryFn: () => supportDataService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The row of the edit form, read from the API every time the dialog opens (never from a cache, so the form always shows what is stored). */
export const useSupportDataRow = (nodeId: SupportDataNodeId, id: number | undefined) =>
  useQuery({
    queryKey: supportDataKeys.row(nodeId, id ?? 0),
    queryFn: () => supportDataService.get(nodeId, id ?? 0),
    select: (result) => result.data,
    enabled: Boolean(id),
    gcTime: 0,
  })

/** One page of countries. */
export const useCountryList = (query: PageQuery) =>
  useQuery({ queryKey: supportDataKeys.countries(query), queryFn: () => supportDataService.countries(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of states, optionally of one country. */
export const useStateList = (query: StateQuery) =>
  useQuery({ queryKey: supportDataKeys.states(query), queryFn: () => supportDataService.states(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The countries for the filter select of the state page: the first page of the maximum size by name, kept for a while. */
export const useCountryOptions = (query: PageQuery) =>
  useQuery({ queryKey: [...supportDataKeys.countries(query), 'options'] as const, queryFn: () => supportDataService.countries(query), select: (result) => result.data.items, staleTime: FIVE_MINUTES_MS })

/** An add answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useCreateSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SupportDataInput): Promise<ApiResult<number>> => supportDataService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: supportDataKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SupportDataUpdateInput): Promise<ApiResult<null>> => supportDataService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: supportDataKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ nodeId, id }: { nodeId: SupportDataNodeId; id: number }) => supportDataService.remove(nodeId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: supportDataKeys.all }),
  })
}
