import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { NewsletterCurrentInput, NewsletterDetail, NewsletterInput, NewsletterOptions, NewsletterQuery, NewsletterRow, NewsletterSupportDataInput, NewsletterUpdateInput } from '../types/Newsletter.types'

const route = (action: string) => apiPath('diocese', 'Newsletter', action)
const supportDataRoute = (action: string) => apiPath('diocese', 'SupportData', action)

/**
 * Newsletter (Diocese API, `NewsletterController`, the shared DPCommon service; menu feature Newsletter under Communication): the diocese issues of the signed-in
 * user's diocese (visibility applied on the server), paged on the server. A save is JSON; the cover and the issue file are sent as multipart after the first save and
 * read back through the API as files (never a bare URL).
 */
export const newsletterService = {
  list: async (query: NewsletterQuery): Promise<ApiResult<PagedResult<NewsletterRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<NewsletterRow>>>(route('GetNewsletterList'), { params: query })),

  get: async (id: number): Promise<ApiResult<NewsletterDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NewsletterDetail>>(route('GetNewsletterById'), { params: { id } })),

  /** The publications, the roles and the live main parishes of the diocese the form may choose. */
  options: async (): Promise<ApiResult<NewsletterOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<NewsletterOptions>>(route('GetNewsletterOptions'))),

  /** Adds a newsletter; the answer's data is the new id (201). */
  create: async (input: NewsletterInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveNewsletter'), input)),

  update: async (input: NewsletterUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNewsletter'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNewsletter'), { params: { id } })),

  /** Marks an issue as the current one of its publication (the server clears the previous one) or clears it. */
  setCurrent: async (input: NewsletterCurrentInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetCurrentNewsletter'), input)),

  /** The cover image as a file. */
  cover: async (newsletterId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetCover'), { params: { newsletterId }, responseType: 'blob' }),

  /** Sends (or replaces) the cover image. */
  uploadCover: async (newsletterId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadCover'), toFormData({ newsletterId, file }))),

  removeCover: async (newsletterId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveCover'), { params: { newsletterId } })),

  /** The issue file (PDF, PNG or JPEG) as a file. */
  issueFile: async (newsletterId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetIssueFile'), { params: { newsletterId }, responseType: 'blob' }),

  /** Sends the issue file; it replaces the stored one. */
  uploadIssueFile: async (newsletterId: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadIssueFile'), toFormData({ newsletterId, file }))),

  removeIssueFile: async (newsletterId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteIssueFile'), { params: { newsletterId } })),

  /** Adds a newsletter publication to the diocese's list (`SupportData/SaveSupportData`, the Data Acquisition right); the answer's data is the new id. */
  createSupportData: async (input: NewsletterSupportDataInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(supportDataRoute('SaveSupportData'), input)),
}
