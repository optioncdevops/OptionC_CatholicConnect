import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  CircularAcknowledgmentQuery, CircularAcknowledgmentReport, CircularDetail, CircularInput, CircularOptions, CircularQuery, CircularRow, CircularStatusInput,
  CircularSupersedeOption, CircularSupersedeQuery, CircularSupportDataInput, CircularUpdateInput,
} from '../types/Circular.types'

const route = (action: string) => apiPath('diocese', 'Circular', action)
const supportDataRoute = (action: string) => apiPath('diocese', 'SupportData', action)

/**
 * Circulars (Diocese API, `CircularController`, the shared DPCommon service; menu feature Circulars under Communication): the diocese circulars of the signed-in user's
 * diocese (visibility applied on the server), paged on the server. A save is JSON; the circular file and the attachments are sent as multipart after the first save and
 * read back through the API as files (never a bare URL). A manager reads the acknowledgment report of a circular per target parish.
 */
export const circularService = {
  list: async (query: CircularQuery): Promise<ApiResult<PagedResult<CircularRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CircularRow>>>(route('GetCircularList'), { params: query })),

  get: async (id: number): Promise<ApiResult<CircularDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CircularDetail>>(route('GetCircularById'), { params: { id } })),

  /** The categories, the issuers, the languages, the roles and the parishes the diocese may choose. */
  options: async (): Promise<ApiResult<CircularOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CircularOptions>>(route('GetCircularOptions'))),

  /** The earlier circulars of the diocese that a circular may supersede (at most 20, searched by number or title prefix). */
  supersedeOptions: async (query: CircularSupersedeQuery): Promise<ApiResult<CircularSupersedeOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CircularSupersedeOption[]>>(route('GetSupersedeOptions'), { params: query })),

  /** Adds a circular; the answer's data is the new id (201). */
  create: async (input: CircularInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCircular'), input)),

  update: async (input: CircularUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCircular'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCircular'), { params: { id } })),

  /** Withdraws (3) or republishes (2) a circular. */
  setStatus: async (input: CircularStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetCircularStatus'), input)),

  /** The circular file (one PDF) as a file. */
  circularFile: async (circularId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetCircularFile'), { params: { circularId }, responseType: 'blob' }),

  /** Sends the circular file; it replaces the stored one. */
  uploadCircularFile: async (circularId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadCircularFile'), toFormData({ circularId, file }))),

  removeCircularFile: async (circularId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCircularFile'), { params: { circularId } })),

  /** One attachment as a file. */
  attachment: async (circularId: number, fileId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetAttachment'), { params: { circularId, fileId }, responseType: 'blob' }),

  /** Sends one attachment (at most 10 per circular). */
  uploadAttachment: async (circularId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadAttachment'), toFormData({ circularId, file }))),

  removeAttachment: async (circularId: number, fileId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteAttachment'), { params: { circularId, fileId } })),

  /** The acknowledgment report of one circular (Diocese portal, manager only): the summary counts and one page of target parishes. */
  acknowledgmentReport: async (query: CircularAcknowledgmentQuery): Promise<ApiResult<CircularAcknowledgmentReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CircularAcknowledgmentReport>>(route('GetAcknowledgmentReport'), { params: query })),

  /** Adds a circular issuer or category to the diocese's lists (`SupportData/SaveSupportData`, the Data Acquisition right); the answer's data is the new id. */
  createSupportData: async (input: CircularSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(supportDataRoute('SaveSupportData'), input)),
}
