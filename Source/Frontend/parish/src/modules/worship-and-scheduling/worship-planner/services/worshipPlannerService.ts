import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  RehearsalInput, RehearsalRow, RehearsalUpdateInput, WorshipItem, WorshipItemInput, WorshipItemOption, WorshipItemOptions, WorshipItemRow,
  WorshipItemUpdateInput, WorshipLookup, WorshipRole, WorshipService, WorshipServiceCloneInput, WorshipServiceInput, WorshipServiceQuery, WorshipServiceRow,
  WorshipServiceUpdateInput, WorshipSetting, WorshipSettingInput, WorshipTeam, WorshipTeamBaseInput, WorshipTeamOptions, WorshipTeamRow, WorshipTeamUpdateInput,
} from '../types/WorshipPlanner.types'

const path = (controller: string, action: string) => apiPath('parish', controller, action)

/**
 * Worship services (Parish API, `WorshipServiceController`, feature 92): the services of the parish, paged, searched and sorted on the server; the defaults of
 * the settings for a new service; add, update (with the template flag), copy (P50, P53) and delete. Every method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const worshipServiceService = {
  list: async (query: WorshipServiceQuery): Promise<ApiResult<PagedResult<WorshipServiceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<WorshipServiceRow>>>(path('WorshipService', 'GetWorshipServices'), { params: query })),

  get: async (id: number): Promise<ApiResult<WorshipService>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipService>>(path('WorshipService', 'GetWorshipService'), { params: { id } })),

  /** The default times of the parish (all null when none are set). */
  options: async (): Promise<ApiResult<WorshipSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipSetting>>(path('WorshipService', 'GetWorshipServiceOptions'))),

  /** Saves a new service; the answer's data is the new id (201). */
  create: async (input: WorshipServiceInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(path('WorshipService', 'SaveWorshipService'), input)),

  update: async (input: WorshipServiceUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(path('WorshipService', 'UpdateWorshipService'), input)),

  /** Copies a service or template with its teams, items, songs and rehearsals; the answer's data is the new id (201). */
  clone: async (input: WorshipServiceCloneInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(path('WorshipService', 'CloneWorshipService'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(path('WorshipService', 'DeleteWorshipService'), { params: { id } })),
}

/** Worship templates (`WorshipTemplateController`, feature 93): the services flagged as templates, and removing the flag. */
export const worshipTemplateService = {
  list: async (query: WorshipServiceQuery): Promise<ApiResult<PagedResult<WorshipServiceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<WorshipServiceRow>>>(path('WorshipTemplate', 'GetWorshipTemplates'), { params: query })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(path('WorshipTemplate', 'RemoveWorshipTemplate'), { params: { id } })),
}

/** Worship settings (`WorshipSettingController`, feature 89): the twelve default times of the parish (P48). */
export const worshipSettingService = {
  get: async (): Promise<ApiResult<WorshipSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipSetting>>(path('WorshipSetting', 'GetWorshipSetting'))),

  save: async (input: WorshipSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(path('WorshipSetting', 'SaveWorshipSetting'), input)),
}

/** The schedule items of a service (`WorshipServiceItemController`, feature 92). */
export const worshipItemService = {
  list: async (serviceId: number): Promise<ApiResult<WorshipItemRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipItemRow[]>>(path('WorshipServiceItem', 'GetWorshipServiceItems'), { params: { serviceId } })),

  get: async (id: number): Promise<ApiResult<WorshipItem>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipItem>>(path('WorshipServiceItem', 'GetWorshipServiceItem'), { params: { id } })),

  options: async (serviceId: number): Promise<ApiResult<WorshipItemOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipItemOptions>>(path('WorshipServiceItem', 'GetWorshipServiceItemOptions'), { params: { serviceId } })),

  create: async (input: WorshipItemInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(path('WorshipServiceItem', 'SaveWorshipServiceItem'), input)),

  update: async (input: WorshipItemUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(path('WorshipServiceItem', 'UpdateWorshipServiceItem'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(path('WorshipServiceItem', 'DeleteWorshipServiceItem'), { params: { id } })),
}

/** The rehearsals of a service (`RehearsalController`, feature 92). */
export const rehearsalService = {
  list: async (serviceId: number): Promise<ApiResult<RehearsalRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RehearsalRow[]>>(path('Rehearsal', 'GetRehearsals'), { params: { serviceId } })),

  options: async (serviceId: number): Promise<ApiResult<WorshipItemOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipItemOption[]>>(path('Rehearsal', 'GetRehearsalOptions'), { params: { serviceId } })),

  create: async (input: RehearsalInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(path('Rehearsal', 'SaveRehearsal'), input)),

  update: async (input: RehearsalUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(path('Rehearsal', 'UpdateRehearsal'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(path('Rehearsal', 'DeleteRehearsal'), { params: { id } })),
}

/** The controller of a team scope: the parish-level teams (`WorshipTeam`, feature 60) or the teams of one service (`WorshipServiceTeam`, feature 92). */
const teamPath = (serviceId: number | undefined, action: string) => path(serviceId === undefined ? 'WorshipTeam' : 'WorshipServiceTeam', action)

/** The teams of the parish or of one service, with their members. */
export const worshipTeamService = {
  list: async (serviceId: number | undefined): Promise<ApiResult<WorshipTeamRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipTeamRow[]>>(teamPath(serviceId, 'GetWorshipTeams'), { params: { serviceId } })),

  get: async (serviceId: number | undefined, id: number): Promise<ApiResult<WorshipTeam>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipTeam>>(teamPath(serviceId, 'GetWorshipTeam'), { params: { id, serviceId } })),

  options: async (serviceId: number | undefined): Promise<ApiResult<WorshipTeamOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipTeamOptions>>(teamPath(serviceId, 'GetWorshipTeamOptions'), { params: { serviceId } })),

  /** The active users of the parish, only those holding the sign-in role when one is given. */
  users: async (serviceId: number | undefined, roleId: number | undefined): Promise<ApiResult<WorshipLookup[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipLookup[]>>(teamPath(serviceId, 'GetWorshipTeamUsers'), { params: { roleId, serviceId } })),

  create: async (input: WorshipTeamBaseInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(teamPath(input.serviceId, 'SaveWorshipTeam'), input)),

  update: async (input: WorshipTeamUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(teamPath(input.serviceId, 'UpdateWorshipTeam'), input)),

  remove: async (serviceId: number | undefined, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(teamPath(serviceId, 'DeleteWorshipTeam'), { params: { id, serviceId } })),
}

/** The worship roles of the parish (`WorshipRoleController`, feature 60). */
export const worshipRoleService = {
  list: async (): Promise<ApiResult<WorshipRole[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorshipRole[]>>(path('WorshipRole', 'GetWorshipRoles'))),

  /** Adds (id 0, 201 with the id) or renames (200) a role. */
  save: async (id: number, name: string): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(path('WorshipRole', 'SaveWorshipRole'), { id, name })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(path('WorshipRole', 'DeleteWorshipRole'), { params: { id } })),
}