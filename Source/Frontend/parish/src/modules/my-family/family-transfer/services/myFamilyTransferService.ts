import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  MyFamilyTransferDestination, MyFamilyTransferDestinationQuery, MyFamilyTransferDetail, MyFamilyTransferInput, MyFamilyTransferItemInput, MyFamilyTransferRow,
  MyFamilyTransferUpdateInput,
} from '../types/MyFamilyTransfer.types'

const route = (action: string) => apiPath('parish', 'MyFamilyTransfer', action)

/**
 * Family Transfer of the Member Portal (Parish API, `MyFamilyTransferController`, feature 306, phase 16 step E): the transfer requests of the signed-in
 * member's own family, the details, a new request (the Head of Family only, checked by the API), the correction and cancel of the member's own request.
 * The family is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const myFamilyTransferService = {
  list: async (): Promise<ApiResult<MyFamilyTransferRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyFamilyTransferRow[]>>(route('GetMyFamilyTransfers'))),

  details: async (id: number): Promise<ApiResult<MyFamilyTransferDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyFamilyTransferDetail>>(route('GetMyFamilyTransfer'), { params: { id } })),

  destinations: async (query: MyFamilyTransferDestinationQuery): Promise<ApiResult<PagedResult<MyFamilyTransferDestination>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyFamilyTransferDestination>>>(route('GetMyFamilyTransferDestinations'), { params: query })),

  create: async (input: MyFamilyTransferInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveMyFamilyTransfer'), input)),

  update: async (input: MyFamilyTransferUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMyFamilyTransfer'), input)),

  cancel: async (input: MyFamilyTransferItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CancelMyFamilyTransfer'), input)),
}
