import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath, apiServiceRoot } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { httpClient } from '@app/config/httpClient'
import { useSession } from '@app/stores/sessionStore'
import { toFormData, type FormValue } from '@app/utilities/multipart'
import type { Diocese, DioceseCreateInput, DioceseInput, DioceseOptions, DioceseSummary, DioceseUpdateInput, DioceseUsersPage, LoginTransfer } from '../types/Diocese.types'

const route = (action: string) => apiPath('parishAcutis', 'Diocese', action)

/**
 * The multipart fields every save sends: the diocese and the optional logo. Never a creator, an account id, a role, a flag or a hash (the
 * API ignores them). The administrator account is added by `create` only: an update never sends it, so the API keeps it as it is.
 */
const dioceseFields = (input: DioceseInput): Record<string, FormValue> => ({
  code: input.code,
  name: input.name,
  motto: input.motto,
  startedOn: input.startedOn,
  establishedOn: input.establishedOn,
  addressLine1: input.addressLine1,
  addressLine2: input.addressLine2,
  city: input.city,
  countryId: input.countryId,
  stateId: input.stateId,
  zipCode: input.zipCode,
  email: input.email,
  mobile: input.mobile,
  phone: input.phone,
  fax: input.fax,
  website: input.website,
  isClosed: input.isClosed,
  logo: input.logo,
})

/**
 * The dioceses of the Acutis portal (ParishAcutis API, `DioceseController`): the list and the users of a diocese are paged, sorted and
 * searched on the server (rule F-14), ids travel in the query string, a save is multipart form data with the optional logo. Every method
 * returns an `ApiResult` with the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const dioceseService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<DioceseSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DioceseSummary>>>(route('GetDioceses'), { params: query })),

  get: async (id: number): Promise<ApiResult<Diocese>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Diocese>>(route('GetDiocese'), { params: { id } })),

  /** The countries and the states (with their country) of the form, in one call. */
  options: async (): Promise<ApiResult<DioceseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseOptions>>(route('GetDioceseOptions'))),

  /** The users of one diocese (paged); the answer carries the diocese name for the page. */
  users: async (id: number, query: PageQuery): Promise<ApiResult<DioceseUsersPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DioceseUsersPage>>(route('GetDioceseUsers'), { params: { id, ...query } })),

  /** The logo of a diocese as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a diocese without a logo is a 404. */
  logo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLogo'), { params: { id }, responseType: 'blob' }),

  /** Adds a diocese with its administrator account; the answer's data is the new id. */
  create: async (input: DioceseCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveDiocese'), toFormData({
      ...dioceseFields(input),
      adminFirstName: input.adminFirstName,
      adminLastName: input.adminLastName,
      adminGender: input.adminGender,
      adminEmail: input.adminEmail,
      password: input.password,
      confirmPassword: input.confirmPassword,
    }))),

  /** Updates a diocese; no administrator value is sent (the account is asked for on an add only and the API keeps it). */
  update: async (id: number, input: DioceseUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDiocese'), toFormData({ ...dioceseFields(input), id, removeLogo: input.removeLogo || null }))),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDiocese'), { params: { id } })),

  /** Asks for a single-use transfer so a Read/Write user can sign in to the Diocese portal as the administrator of a diocese ("sign in as"); the tab that opens is the feedback. */
  createLoginTransfer: async (id: number): Promise<ApiResult<LoginTransfer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LoginTransfer>>(route('CreateLoginTransfer'), null, { params: { id } })),
}

/**
 * The Report API behind the gateway (`{VITE_API_BASE_URL}/report/`): the DevExpress report viewer adds its endpoint `DXXRDV` and sends its own
 * requests (they do not go through httpClient), so the Diocese Report gives it this address and `reportViewerAuthorization`.
 */
export const reportViewerHost = (): string => `${env.apiBaseUrl.replace(/\/+$/, '')}${apiServiceRoot('report')}`

/** The Authorization header value of the signed-in user for the viewer's requests, read at each request; `undefined` when signed out. */
export const reportViewerAuthorization = (): string | undefined => {
  const { token } = useSession.getState()
  return token ? `Bearer ${token}` : undefined
}
