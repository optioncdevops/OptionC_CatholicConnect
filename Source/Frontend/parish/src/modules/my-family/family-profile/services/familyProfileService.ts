import { notFoundAsNull } from '@app/api/notFoundAsNull'
import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyProfile, FamilyProfileOptions, FamilyProfileUpdateInput, FamilySacramentStatus, MyHouseholdSummary } from '../types/FamilyProfile.types'

const route = (action: string) => apiPath('parish', 'FamilyProfile', action)
const memberProfileRoute = (action: string) => apiPath('parish', 'MemberProfile', action)
const sacramentalRecordRoute = (action: string) => apiPath('parish', 'SacramentalRecord', action)
const profileRoute = (action: string) => apiPath('parish', 'Profile', action)
const householdRoute = (action: string) => apiPath('parish', 'MyHousehold', action)

/**
 * Family Profile (Parish API, `FamilyProfileController`, feature 301, phase 16 step B and script 860): the signed-in member's own family, the Head of
 * Family's update of the contact and address (when General Settings allows it), the members' photos and the family's sacrament status. No family or
 * member of the caller is sent; the server finds them from the token and refuses a member outside the family. Every method returns an `ApiResult` with the
 * API's message (rule F-11), except `memberPhoto`, which is the image itself.
 */
export const familyProfileService = {
  get: async (): Promise<ApiResult<FamilyProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyProfile>>(route('GetMyFamilyProfile'))),

  /** The Head of Family's update; refused (403) when the setting is off or the caller is not the head. */
  update: async (input: FamilyProfileUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMyFamily'), input)),

  /** The countries and states of the Edit Family Info dialog, in one call. */
  options: async (): Promise<ApiResult<FamilyProfileOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilyProfileOptions>>(profileRoute('GetProfileOptions'))),

  /** The photo of a member of the family as an image (it needs the bearer token), or `null` when the member has none (the API answers 404). */
  memberPhoto: async (memberId: number): Promise<Blob | null> =>
    await notFoundAsNull(httpClient.get<Blob>(memberProfileRoute('GetMyMemberPhoto'), { params: { memberId }, responseType: 'blob' })),

  /** The sacraments received by the members whose records the caller may see (the member, or the whole family for its head). */
  sacramentStatus: async (): Promise<ApiResult<FamilySacramentStatus[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FamilySacramentStatus[]>>(sacramentalRecordRoute('GetMySacramentStatus'))),

  /** The household of the member's family (`MyHouseholdController`, Family Profile right); `data` is null when the family is in no household. */
  household: async (): Promise<ApiResult<MyHouseholdSummary | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyHouseholdSummary | null>>(householdRoute('GetMyHousehold'))),
}
