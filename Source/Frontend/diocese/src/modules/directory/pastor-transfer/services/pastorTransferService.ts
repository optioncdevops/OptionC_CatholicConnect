import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PastorTransferInput, PastorTransferQuery, TransferCluster, TransferParish, TransferPastor } from '../types/PastorTransfer.types'

const route = (action: string) => apiPath('diocese', 'PastorTransfer', action)

/**
 * The pastor transfer of the signed-in user's diocese (Diocese API, `PastorTransferController`): the list is paged, sorted and searched on the server
 * (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const pastorTransferService = {
  /** One page of the pastors, associate pastors and assistant pastors with the parish each serves; `parishId` limits the list to one parish. */
  listPastors: async (query: PastorTransferQuery): Promise<ApiResult<PagedResult<TransferPastor>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TransferPastor>>>(route('GetTransferPastors'), { params: query })),

  /** The parishes a person may be transferred to. */
  listParishes: async (): Promise<ApiResult<TransferParish[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TransferParish[]>>(route('GetTransferParishes'))),

  /** The clusters a person may be transferred to (type Cluster Parish), each with its main parish. */
  listClusters: async (): Promise<ApiResult<TransferCluster[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TransferCluster[]>>(route('GetTransferClusters'))),

  /** Moves the people of the transfer, all or none; the answer's data is the number of people moved. */
  transfer: async (input: PastorTransferInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('TransferPastors'), input)),
}
