import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ConnectCard, ConnectCardInput, ConnectCardOptions, ConnectCardQuery, ConnectCardRow } from '../types/ConnectCard.types'

const route = (action: string) => apiPath('parish', 'ConnectCard', action)

const fields = (input: ConnectCardInput) => ({
  id: input.id,
  typeId: input.typeId,
  name: input.name,
  dateFrom: input.dateFrom,
  dateTo: input.dateTo,
  link: input.link,
  content: input.content,
  footer: input.footer,
  roleIds: input.roleIds,
  background: input.background,
  removeBackground: input.removeBackground,
})

/**
 * Connect cards (Parish API, `ConnectCardController`, feature 18): the cards the signed-in user may see (the audience and the dates applied on the server,
 * P58), paged on the server; a save is multipart (the fields, the roles and the background image); the images are read back through the API; only the author
 * changes a card.
 */
export const connectCardService = {
  list: async (query: ConnectCardQuery): Promise<ApiResult<PagedResult<ConnectCardRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ConnectCardRow>>>(route('GetConnectCards'), { params: query })),

  get: async (id: number): Promise<ApiResult<ConnectCard>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ConnectCard>>(route('GetConnectCard'), { params: { id } })),

  options: async (): Promise<ApiResult<ConnectCardOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ConnectCardOptions>>(route('GetConnectCardOptions'))),

  background: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetConnectCardBackground'), { params: { id }, responseType: 'blob' }),

  image: async (cardId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetConnectCardImage'), { params: { cardId, id }, responseType: 'blob' }),

  create: async (input: ConnectCardInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveConnectCard'), toFormData(fields(input)))),

  update: async (input: ConnectCardInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateConnectCard'), toFormData(fields(input)))),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteConnectCard'), { params: { id } })),

  addImage: async (cardId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveConnectCardImage'), toFormData({ cardId, file }))),

  removeImage: async (cardId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteConnectCardImage'), { params: { cardId, id } })),
}