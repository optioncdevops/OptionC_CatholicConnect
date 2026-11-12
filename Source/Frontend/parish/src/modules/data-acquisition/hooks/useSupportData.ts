import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { supportDataService } from '../services/supportDataService'
import type { SupportDataInput, SupportDataNodeId, SupportDataQuery, SupportDataUpdateInput } from '../types/DataAcquisition.types'

/** Query keys of the Data Acquisition module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const supportDataKeys = {
  all: ['support-data'] as const,
  list: (query: SupportDataQuery) => ['support-data', 'list', query] as const,
  studyLevels: ['support-data', 'study-levels'] as const,
  row: (supportDataId: SupportDataNodeId, id: number) => ['support-data', 'row', supportDataId, id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the chosen node; the previous rows stay on screen while the next page loads. */
export const useSupportDataList = (query: SupportDataQuery) =>
  useQuery({ queryKey: supportDataKeys.list(query), queryFn: () => supportDataService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The study levels of the parish for the Program form and the Program list filter: fetched when needed and kept; a save of any node refetches them. */
export const useStudyLevelOptions = (enabled: boolean) =>
  useQuery({ queryKey: supportDataKeys.studyLevels, queryFn: () => supportDataService.studyLevelOptions(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The row of the edit form, read from the API every time the modal opens (never from a cache, so the form always shows what is stored). */
export const useSupportDataRow = (supportDataId: SupportDataNodeId, id: number | undefined) =>
  useQuery({
    queryKey: supportDataKeys.row(supportDataId, id ?? 0),
    queryFn: () => supportDataService.get(supportDataId, id ?? 0),
    select: (result) => result.data,
    enabled: Boolean(id),
    gcTime: 0,
  })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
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
    mutationFn: ({ supportDataId, id }: { supportDataId: SupportDataNodeId; id: number }) => supportDataService.remove(supportDataId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: supportDataKeys.all }),
  })
}
