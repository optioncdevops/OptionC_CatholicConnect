import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData, type FormValue } from '@app/utilities/multipart'
import type { Parish, ParishCreateInput, ParishInput, ParishListQuery, ParishOptions, ParishSummary, ParishUpdateInput, ParishUsersPage, LoginTransfer, UserLoginTransferRequest } from '../types/Parish.types'

const route = (action: string) => apiPath('parishAcutis', 'Parish', action)

/**
 * The multipart fields both saves share: the parish and the optional logo. Never a creator, an account id, a role, a flag or a hash (the
 * API ignores them). The administrator account is added by the add only: an update never sends it, so the API keeps it as it is.
 */
const parishFields = (input: ParishInput): Record<string, FormValue> => ({
  code: input.code,
  name: input.name,
  patron: input.patron,
  startedOn: input.startedOn,
  establishedOn: input.establishedOn,
  addressLine1: input.addressLine1,
  addressLine2: input.addressLine2,
  city: input.city,
  countryId: input.countryId,
  stateId: input.stateId,
  zipCode: input.zipCode,
  mobile: input.mobile,
  landline: input.landline,
  email: input.email,
  website: input.website,
  isMemberRegistrationEnabled: input.isMemberRegistrationEnabled,
  customersType: input.customersType,
  parishPriest: input.parishPriest,
  logo: input.logo,
})

/** The body of an add: the fields, the diocese, the parish priest, the pastors and the two clergy lists (one form part per person) and the administrator account with the password pair. */
const toParishCreateFormData = (input: ParishCreateInput): FormData =>
  toFormData({
    ...parishFields(input),
    dioceseId: input.dioceseId,
    pastorId: input.pastorId,
    adminFirstName: input.adminFirstName,
    adminLastName: input.adminLastName,
    adminGender: input.adminGender,
    adminEmail: input.adminEmail,
    password: input.password,
    confirmPassword: input.confirmPassword,
    pastorIds: input.pastorIds,
    associatePastorIds: input.associatePastorIds,
    assistantPastorIds: input.assistantPastorIds,
  })

/** The body of an update: the fields, the id and `removeLogo` (never the diocese, the clergy or the administrator account). */
const toParishUpdateFormData = (id: number, input: ParishUpdateInput): FormData =>
  toFormData({ ...parishFields(input), id, removeLogo: input.removeLogo || null })

/**
 * The parishes of the Acutis portal (ParishAcutis API, `ParishController`): the list and the users of a parish are paged, sorted and
 * searched on the server (rule F-14), ids travel in the query string, a save is multipart form data with the optional logo. Every method
 * returns an `ApiResult` with the API's message (rule F-11), except `logo`, which is the image file itself.
 */
export const parishService = {
  /** One page of the main parishes of every diocese, or of the diocese in `dioceseId`. */
  list: async (query: ParishListQuery): Promise<ApiResult<PagedResult<ParishSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishSummary>>>(route('GetParishes'), { params: query })),

  /** One parish with its administrator account. */
  get: async (id: number): Promise<ApiResult<Parish>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Parish>>(route('GetParish'), { params: { id } })),

  /** The dioceses, countries and states, and (when `dioceseId` is given) the free pastors and the clergy of that diocese. */
  options: async (dioceseId?: number): Promise<ApiResult<ParishOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishOptions>>(route('GetParishOptions'), { params: { dioceseId } })),

  /** The users of one parish (paged); the answer carries the parish and diocese names for the page title. */
  users: async (id: number, query: PageQuery): Promise<ApiResult<ParishUsersPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishUsersPage>>(route('GetParishUsers'), { params: { id, ...query } })),

  /** The logo of a parish as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a parish without a logo is a 404. */
  logo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLogo'), { params: { id }, responseType: 'blob' }),

  /** Adds a parish with its administrator account, pastor and clergy; the answer's data is the new id. */
  create: async (input: ParishCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveParish'), toParishCreateFormData(input))),

  /** Updates a parish (the state and the registration switch are saved); no administrator value is sent, the API keeps the account. */
  update: async (id: number, input: ParishUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateParish'), toParishUpdateFormData(id, input))),

  /** Deletes a parish and its administrator account (a parish that other records refer to is refused with a 409). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteParish'), { params: { id } })),

  /** Asks for a single-use transfer so a Read/Write user can sign in to the Parish portal as the administrator of a parish ("sign in as"); the tab that opens is the feedback. */
  createLoginTransfer: async (id: number): Promise<ApiResult<LoginTransfer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LoginTransfer>>(route('CreateLoginTransfer'), null, { params: { id } })),

  /** Asks for a single-use transfer so a Read/Write user can sign in to the Parish portal as one user of a parish (the Sign In action of the Parish Users page). */
  createUserLoginTransfer: async (request: UserLoginTransferRequest): Promise<ApiResult<LoginTransfer>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LoginTransfer>>(route('CreateUserLoginTransfer'), null, { params: { id: request.id, userId: request.userId } })),
}
