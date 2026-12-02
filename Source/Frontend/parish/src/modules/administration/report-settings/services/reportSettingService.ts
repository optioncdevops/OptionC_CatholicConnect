import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { CertificateTemplate, CertificateTemplateInput, CustomCertificateTemplateInput } from '../types/ReportSetting.types'

const route = (action: string) => apiPath('parish', 'CertificateTemplate', action)

/**
 * Report Settings (Parish API, `CertificateTemplateController`): the certificate templates of each sacrament, the parish's choice and its custom templates.
 * The parish is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11), except `image`,
 * which is the image file itself.
 */
export const reportSettingService = {
  templates: async (): Promise<ApiResult<CertificateTemplate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateTemplate[]>>(route('GetCertificateTemplates'))),

  saveTemplate: async (input: CertificateTemplateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveCertificateTemplate'), input)),

  /** The preview image of a template (it needs the bearer token, so an `<img src>` cannot fetch it); a template without one is a 404. */
  image: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetCertificateTemplateImage'), { params: { id }, responseType: 'blob' }),

  /** Adds a custom template with its preview image (multipart); the answer's data is the new template id (201). */
  addTemplate: async (input: CustomCertificateTemplateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCustomCertificateTemplate'), toFormData({ ...input }))),

  removeTemplate: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCustomCertificateTemplate'), { params: { id } })),
}
