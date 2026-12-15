import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath, apiServiceRoot } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { toFormData } from '@app/utilities/multipart'
import { withoutTrailingSlash } from '@app/utilities/valueConvert'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateCreateInput, CertificateTemplateForAllParishesInput, CertificateTemplateUpdateInput } from '../types/ReportSetting.types'

const route = (action: string) => apiPath('diocese', 'CertificateTemplate', action)

/**
 * Report Settings (Diocese API, `CertificateTemplateController`): the certificate templates of each sacrament (built-in and the diocese's own), the diocese's own
 * templates created, edited (with their banner) and deleted here, and the template set for all the parishes of the diocese. The diocese is never sent: the API
 * takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const reportSettingService = {
  templates: async (): Promise<ApiResult<CertificateTemplate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateTemplate[]>>(route('GetCertificateTemplates'))),

  /** Creates a diocese template (multipart, with an optional banner), blank or as an independent copy; answers its id and code, which the designer opens. */
  createTemplate: async (input: CertificateTemplateCreateInput): Promise<ApiResult<CertificateTemplateCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CertificateTemplateCreated>>(route('CreateCertificateTemplate'), toFormData({ ...input }))),

  /** Changes the name, the description and the banner of a diocese template (multipart). */
  updateTemplate: async (input: CertificateTemplateUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCertificateTemplate'), toFormData({ ...input }))),

  deleteTemplate: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCertificateTemplate'), { params: { id } })),

  /** Sets a template for all the parishes of the diocese: each one prints the sacrament's certificate with it (their own choice of that sacrament is cleared). */
  setForAllParishes: async (input: CertificateTemplateForAllParishesInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetCertificateTemplateForAllParishes'), input)),

  /** Stops setting a template for all the parishes (each parish then prints its own choice, else the default). */
  clearForAllParishes: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('ClearCertificateTemplateForAllParishes'), { params: { id } })),

  /** The banner of a diocese template as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a template without one is a 404. */
  banner: async (id: number): Promise<Blob> => await httpClient.get<Blob>(route('GetCertificateTemplateBanner'), { params: { id }, responseType: 'blob' }),
}

/**
 * The Report API behind the gateway (`{VITE_API_BASE_URL}/report/`): the DevExpress certificate designer adds its endpoints (`DXXRD`, and `DXXRDV` for its
 * Preview) and sends its own requests (they do not go through httpClient), so the designer page gives it this address and `reportDesignerAuthorization`.
 */
export const reportDesignerHost = (): string => `${withoutTrailingSlash(env.apiBaseUrl)}${apiServiceRoot('report')}`

/** The Authorization header value of the signed-in user for the designer's requests, read at each request; `undefined` when signed out. */
export const reportDesignerAuthorization = (): string | undefined => {
  const { token } = useSession.getState()
  return token ? `Bearer ${token}` : undefined
}
