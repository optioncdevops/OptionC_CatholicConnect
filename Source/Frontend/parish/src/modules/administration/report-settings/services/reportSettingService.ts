import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CertificateTemplate, CertificateTemplateInput } from '../types/ReportSetting.types'

const route = (action: string) => apiPath('parish', 'CertificateTemplate', action)

/**
 * Report Settings (Parish API, `CertificateTemplateController`): the certificate templates of each sacrament and the parish's choice. The parish is never
 * sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const reportSettingService = {
  templates: async (): Promise<ApiResult<CertificateTemplate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateTemplate[]>>(route('GetCertificateTemplates'))),

  saveTemplate: async (input: CertificateTemplateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveCertificateTemplate'), input)),
}
