import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { Newsletter, NewsletterInput, NewsletterQuery } from '../types/Newsletter.types'

const route = (action: string) => apiPath('parish', 'Newsletter', action)

/**
 * Newsletters (Parish API, `NewsletterController`, feature 20): the newsletters of the parish, paged on the server with an optional date range; a save is
 * multipart (the name, the dates and the file: a PDF, JPEG or PNG, P57); the file is read back through the API. The parish is never sent.
 */
export const newsletterService = {
  list: async (query: NewsletterQuery): Promise<ApiResult<PagedResult<Newsletter>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Newsletter>>>(route('GetNewsletters'), { params: query })),

  /** The file of a newsletter as a `Blob` for the page to save. */
  file: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetNewsletterFile'), { params: { id }, responseType: 'blob' }),

  create: async (input: NewsletterInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveNewsletter'), toFormData({ name: input.name, dateFrom: input.dateFrom, dateTo: input.dateTo, file: input.file }))),

  update: async (input: NewsletterInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNewsletter'), toFormData({ id: input.id, name: input.name, dateFrom: input.dateFrom, dateTo: input.dateTo, file: input.file }))),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteNewsletter'), { params: { id } })),
}