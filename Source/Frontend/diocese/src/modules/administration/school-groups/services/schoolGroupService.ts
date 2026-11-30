import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { LegacySchoolGroupDetails, LegacySchoolGroupList, SchoolGroupInput } from '../types/SchoolGroup.types'

/** A legacy school group route through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/SchoolGroup/{Action}`). */
const route = (action: string) => apiPath('diocese', 'Legacy/SchoolGroup', action)

/** The legacy details page reads `-1` as "a new group" (only the option lists). */
const NEW_GROUP_ID = -1

/**
 * The school groups of the diocese in the legacy school system (menu "Administration" > "School Group List", feature 53). The Diocese API
 * adds the diocese from the token and checks the right (Read/Write for a save or a delete). Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const schoolGroupService = {
  list: async (): Promise<ApiResult<LegacySchoolGroupList | unknown[] | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacySchoolGroupList | unknown[] | null>>(route('GetSchoolGroupListPage'))),

  /** The group (none for a new one) and every school and member of the diocese it may hold. */
  details: async (id: number | undefined): Promise<ApiResult<LegacySchoolGroupDetails | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacySchoolGroupDetails | null>>(route('GetSchoolGroupDetailsPage'), { params: { schoolGroupId: id ?? NEW_GROUP_ID } })),

  create: async (input: SchoolGroupInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('InsertSchoolGroup'), input)),

  update: async (input: SchoolGroupInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UpdateSchoolGroup'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSchoolGroup'), { params: { schoolGroupId: id } })),
}
