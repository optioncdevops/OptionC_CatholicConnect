import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath, apiServiceRoot } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { toFormData } from '@app/utilities/multipart'
import { withoutTrailingSlash } from '@app/utilities/valueConvert'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateCreateInput, CertificateTemplateInput, CertificateTemplateUpdateInput } from '../types/ReportSetting.types'

const route = (action: string) => apiPath('parish', 'CertificateTemplate', action)

/**
 * Report Settings (Parish API, `CertificateTemplateController`): the certificate templates of each sacrament, the parish's choice, and the parish's own templates
 * created, renamed and deleted here. The parish is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const reportSettingService = {
  templates: async (): Promise<ApiResult<CertificateTemplate[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateTemplate[]>>(route('GetCertificateTemplates'))),

  saveTemplate: async (input: CertificateTemplateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveCertificateTemplate'), input)),

  /** Creates a parish template, blank or as an independent copy; answers its id and code, which the designer opens. */
  createTemplate: async (input: CertificateTemplateCreateInput): Promise<ApiResult<CertificateTemplateCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CertificateTemplateCreated>>(route('CreateCertificateTemplate'), input)),

  updateTemplate: async (input: CertificateTemplateUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateCertificateTemplate'), input)),

  deleteTemplate: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteCertificateTemplate'), { params: { id } })),

  /** The banner of a parish template as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a template without one is a 404. */
  banner: async (id: number): Promise<Blob> => await httpClient.get<Blob>(route('GetCertificateTemplateBanner'), { params: { id }, responseType: 'blob' }),

  /** Uploads the banner of a parish template (PNG or JPEG, at most 1 MB); the previous one is replaced. */
  uploadBanner: async (id: number, banner: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadCertificateTemplateBanner'), toFormData({ id, banner }))),

  removeBanner: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveCertificateTemplateBanner'), { params: { id } })),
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
