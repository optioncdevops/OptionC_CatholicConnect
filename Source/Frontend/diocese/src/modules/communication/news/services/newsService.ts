import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { NewsDetail, NewsInput, NewsOptions, NewsQuery, NewsRow, NewsSupportDataInput, NewsUpdateInput } from '../types/News.types'

const route = (action: string) => apiPath('diocese', 'News', action)
const supportDataRoute = (action: string) => apiPath('diocese', 'SupportData', action)

/**
 * News (Diocese API, `NewsController`, the shared DPCommon service; menu feature News 59, a top-level item): the diocese items of the signed-in user's
 * diocese (visibility applied on the server), paged on the server. A save is JSON; the banner, the gallery images and the attachments
 * are sent one by one as multipart after the first save and read back through the API as files (never a bare URL).
 */
export const newsService = {
  list: async (query: NewsQuery): Promise<ApiResult<PagedResult<NewsRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<NewsRow>>>(route('GetNewsList'), { params: query })),

  get: async (id: number): Promise<ApiResult<NewsDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NewsDetail>>(route('GetNewsById'), { params: { id } })),

  /** The categories, the roles and the live main parishes of the diocese the form may choose. */
  options: async (): Promise<ApiResult<NewsOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NewsOptions>>(route('GetNewsOptions'))),

  /** Adds an item; the answer's data is the new id (201). */
  create: async (input: NewsInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveNews'), input)),

  update: async (input: NewsUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNews'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNews'), { params: { id } })),

  /** The banner image as a file. */
  banner: async (newsId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetBanner'), { params: { newsId }, responseType: 'blob' }),

  /** Sends (or replaces) the banner image. */
  uploadBanner: async (newsId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadBanner'), toFormData({ newsId, file }))),

  removeBanner: async (newsId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveBanner'), { params: { newsId } })),

  /** A gallery image or an attachment as a file. */
  file: async (newsId: number, fileId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetFile'), { params: { newsId, fileId }, responseType: 'blob' }),

  /** Sends one gallery image (`kind` 1) or attachment (`kind` 2); the answer's data is the new file id (201). */
  uploadFile: async (newsId: number, kind: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('UploadFile'), toFormData({ newsId, kind, file }))),

  removeFile: async (newsId: number, fileId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFile'), { params: { newsId, fileId } })),

  /** Adds a news category to the diocese's list (`SupportData/SaveSupportData`, the Data Acquisition right); the answer's data is the new id. */
  createSupportData: async (input: NewsSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(supportDataRoute('SaveSupportData'), input)),
}
