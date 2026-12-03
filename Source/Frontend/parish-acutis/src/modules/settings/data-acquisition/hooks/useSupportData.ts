import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult, PagedResult } from '@app/api/unwrapEnvelope'
import { invalidateRoleLists, invalidateSupportLookups } from '@app/config/crossModuleCache'
import { acutisRoleService, supportDataService } from '../services/supportDataService'
import type { DataAcquisitionListQuery, DataAcquisitionNodeId, SupportDataFormValues, SupportDataRow } from '../types/DataAcquisition.types'
import { fromAcutisRole, fromAcutisRolePage, isSupportDataNode, toAcutisRoleInput, toAcutisRoleUpdateInput, toInput, toUpdateInput } from '../utils/dataAcquisitionUtils'

/** Query keys of the Data Acquisition module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const supportDataKeys = {
  all: ['support-data'] as const,
  list: (query: DataAcquisitionListQuery) => ['support-data', 'list', query] as const,
  countries: ['support-data', 'countries'] as const,
  row: (nodeId: DataAcquisitionNodeId, id: number) => ['support-data', 'row', nodeId, id] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the chosen tab (a SupportData list or the Acutis roles, both as grid rows); the previous rows stay on screen while the next page loads. */
export const useSupportDataList = (list: DataAcquisitionListQuery, enabled: boolean) =>
  useQuery({
    queryKey: supportDataKeys.list(list),
    queryFn: async (): Promise<PagedResult<SupportDataRow>> =>
      list.kind === 'acutisRole' ? fromAcutisRolePage((await acutisRoleService.list(list.query)).data) : (await supportDataService.list(list.query)).data,
    enabled,
    placeholderData: keepPreviousData,
  })

/** The countries of the State form and of the State list filter: about 232 rows, fetched when needed and kept. */
export const useCountryOptions = (enabled: boolean) =>
  useQuery({ queryKey: supportDataKeys.countries, queryFn: () => supportDataService.countryOptions(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The row of the edit form, read from the API every time the modal opens (never from a cache, so the form always shows what is stored). */
export const useSupportDataRow = (nodeId: DataAcquisitionNodeId, id: number | undefined) =>
  useQuery({
    queryKey: supportDataKeys.row(nodeId, id ?? 0),
    queryFn: async (): Promise<SupportDataRow> =>
      isSupportDataNode(nodeId) ? (await supportDataService.get(nodeId, id ?? 0)).data : fromAcutisRole((await acutisRoleService.get(id ?? 0)).data),
    enabled: Boolean(id),
    gcTime: 0,
  })

/** After a change: the lists of the page, and the other pages' copies (the lookups of a SupportData list, the role selects and Role Details for an Acutis role). */
const refreshAfterChange = async (client: QueryClient, nodeId: DataAcquisitionNodeId): Promise<void> => {
  await Promise.all([client.invalidateQueries({ queryKey: supportDataKeys.all }), isSupportDataNode(nodeId) ? invalidateSupportLookups(client) : invalidateRoleLists(client)])
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ nodeId, values }: { nodeId: DataAcquisitionNodeId; values: SupportDataFormValues }): Promise<ApiResult<number>> =>
      isSupportDataNode(nodeId) ? supportDataService.create(toInput(nodeId, values)) : acutisRoleService.create(toAcutisRoleInput(values)),
    onSuccess: async (_result, { nodeId }) => { await refreshAfterChange(client, nodeId) },
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ nodeId, id, values }: { nodeId: DataAcquisitionNodeId; id: number; values: SupportDataFormValues }): Promise<ApiResult<null>> =>
      isSupportDataNode(nodeId) ? supportDataService.update(toUpdateInput(nodeId, id, values)) : acutisRoleService.update(toAcutisRoleUpdateInput(id, values)),
    onSuccess: async (_result, { nodeId }) => { await refreshAfterChange(client, nodeId) },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteSupportData() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ nodeId, id }: { nodeId: DataAcquisitionNodeId; id: number }): Promise<ApiResult<null>> =>
      isSupportDataNode(nodeId) ? supportDataService.remove(nodeId, id) : acutisRoleService.remove(id),
    onSuccess: async (_result, { nodeId }) => { await refreshAfterChange(client, nodeId) },
  })
}
