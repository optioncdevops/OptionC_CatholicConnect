import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CommunityDirectoryCouncil,
  CommunityDirectoryFamily,
  CommunityDirectoryFamilyQuery,
  CommunityDirectoryMeeting,
  CommunityDirectoryMinistry,
  CommunityDirectoryMinistryQuery,
  CommunityDirectoryParish,
  CommunityDirectoryQuery,
  CommunityDirectorySchool,
  CommunityDirectorySearchHit,
  CommunityDirectoryStaff,
  CommunityDirectorySummary,
} from '../types/CommunityDirectory.types'

const route = (action: string) => apiPath('parish', 'CommunityDirectory', action)

const get = async <T>(action: string, params?: object): Promise<ApiResult<T>> => unwrapEnvelope(await httpClient.get<ApiResponse<T>>(route(action), { params }))

/**
 * The read-only Community Directory of the signed-in user's parish (Parish API, `CommunityDirectoryController`, feature 311; the parish is the token's): the
 * counts, the tabs and the search. Growing lists are paged and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message.
 */
export const communityDirectoryService = {
  /** The counts of the directory. */
  summary: (): Promise<ApiResult<CommunityDirectorySummary>> => get('GetCommunityDirectorySummary'),

  /** One page of the families (optionally of one first letter). */
  families: (query: CommunityDirectoryFamilyQuery): Promise<ApiResult<PagedResult<CommunityDirectoryFamily>>> => get('GetCommunityDirectoryFamilies', query),

  /** The first letters of the family names. */
  letters: (): Promise<ApiResult<string[]>> => get('GetCommunityDirectoryLetters'),

  /** One page of the staff who are not archived. */
  staff: (query: CommunityDirectoryQuery): Promise<ApiResult<PagedResult<CommunityDirectoryStaff>>> => get('GetCommunityDirectoryStaff', query),

  /** One page of the associations, councils or communities (by kind). */
  ministries: (query: CommunityDirectoryMinistryQuery): Promise<ApiResult<PagedResult<CommunityDirectoryMinistry>>> => get('GetCommunityDirectoryMinistries', query),

  /** The parish card, the clergy and the recurring Mass times. */
  parish: (): Promise<ApiResult<CommunityDirectoryParish>> => get('GetCommunityDirectoryParish'),

  /** The active councils with their members. */
  councils: (): Promise<ApiResult<CommunityDirectoryCouncil[]>> => get('GetCommunityDirectoryCouncils'),

  /** The next and the last council meetings. */
  meetings: (): Promise<ApiResult<CommunityDirectoryMeeting[]>> => get('GetCommunityDirectoryMeetings'),

  /** The schools of the parish with their staff. */
  schools: (): Promise<ApiResult<CommunityDirectorySchool[]>> => get('GetCommunityDirectorySchools'),

  /** One page of the search across families, staff and ministries. */
  search: (query: CommunityDirectoryQuery): Promise<ApiResult<PagedResult<CommunityDirectorySearchHit>>> => get('SearchCommunityDirectory', query),
}
