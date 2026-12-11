import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Cluster, ClusterInput, ClusterOptions, ClusterQuery, ClusterSummary } from '../types/Cluster.types'

const route = (action: string) => apiPath('diocese', 'Cluster', action)

/**
 * The clusters of the signed-in user's diocese (Diocese API, `ClusterController`): a cluster groups two or more parishes around a main parish. The list is
 * paged, sorted and searched on the server (rule F-14) and can be limited to one parish; ids travel in the query string. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const clusterService = {
  list: async (query: ClusterQuery): Promise<ApiResult<PagedResult<ClusterSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ClusterSummary>>>(route('GetClusters'), { params: query })),

  get: async (id: number): Promise<ApiResult<Cluster>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Cluster>>(route('GetCluster'), { params: { id } })),

  options: async (): Promise<ApiResult<ClusterOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ClusterOptions>>(route('GetClusterOptions'))),

  /** Adds a cluster; the answer's data is the new id. */
  create: async (input: ClusterInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCluster'), input)),

  update: async (id: number, input: ClusterInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCluster'), { ...input, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCluster'), { params: { id } })),
}
