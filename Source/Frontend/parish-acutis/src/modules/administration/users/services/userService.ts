import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData, type FormValue } from '@app/utilities/multipart'
import type { RoleOption, User, UserCreateInput, UserInput, UserPasswordInput, UserStatusInput, UserSummary, UserUpdateInput } from '../types/User.types'

const route = (action: string) => apiPath('parishAcutis', 'User', action)

const userFields = (input: UserInput): Record<string, FormValue> => ({
  firstName: input.firstName,
  middleName: input.middleName,
  lastName: input.lastName,
  gender: input.gender,
  homePhone: input.homePhone,
  cellPhone: input.cellPhone,
  officePhone: input.officePhone,
  address1: input.address1,
  address2: input.address2,
  city: input.city,
  countryId: input.countryId,
  stateId: input.stateId,
  zipCode: input.zipCode,
  email: input.email,
  roleId: input.roleId,
  isActive: input.isActive,
  photo: input.photo,
})

/**
 * The Acutis users (ParishAcutis API, `UserController`): the list is paged, sorted (`name`, `email`, `role`, `status`) and searched on the
 * server (rule F-14), ids travel in the query string, a save is multipart form data with the optional photo. Every method returns an
 * `ApiResult` with the API's message (rule F-11), except `photo`, which is the image file itself.
 */
export const userService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<UserSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<UserSummary>>>(route('GetUsers'), { params: query })),

  get: async (id: number): Promise<ApiResult<User>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<User>>(route('GetUser'), { params: { id } })),

  roles: async (): Promise<ApiResult<RoleOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RoleOption[]>>(route('GetRoles'))),

  /** The photo of a user as an image (it needs the bearer token, so an `<img src>` cannot fetch it); a user without a photo is a 404. */
  photo: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetPhoto'), { params: { id }, responseType: 'blob' }),

  /** Adds a user; the answer's data is the new id. */
  create: async (input: UserCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveUser'), toFormData({ ...userFields(input), password: input.password, confirmPassword: input.confirmPassword }))),

  /** Updates what the form edits; the password is not part of it. */
  update: async (id: number, input: UserUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateUser'), toFormData({ ...userFields(input), id, removePhoto: input.removePhoto || null }))),

  /** Activates or deactivates an account (the API refuses the own account and the last active Acutis Admin). */
  setStatus: async (input: UserStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateUserStatus'), input)),

  /** Sets the password of another account (the own password is changed on the profile page). */
  resetPassword: async (input: UserPasswordInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ResetUserPassword'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteUser'), { params: { id } })),
}
