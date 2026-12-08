import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { EmployerProfile, EmployerProfileInput } from '../types/EmployerProfile.types'

const route = (action: string) => apiPath('jobPortal', 'Employer', action)

/**
 * The employer profile of the poster's unit (Job Portal API, `EmployerController`, poster accounts only): the about text, the website and the logo. The unit
 * is the token account's. The logo is read through the API with the token (never a bare URL) and sent as multipart.
 */
export const employerProfileService = {
  get: async (): Promise<ApiResult<EmployerProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EmployerProfile>>(route('GetEmployer'))),

  save: async (input: EmployerProfileInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(route('SaveEmployer'), input)),

  /** The logo as a file. */
  logo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetEmployerLogo'), { responseType: 'blob' }),

  /** Sends (or replaces) the logo. */
  uploadLogo: async (file: File): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<unknown>>(route('SaveEmployerLogo'), toFormData({ file }))),

  removeLogo: async (): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<unknown>>(route('DeleteEmployerLogo'))),
}
