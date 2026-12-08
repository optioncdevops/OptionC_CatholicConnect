import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  InvitationInput, InviteJobQuery, InviteJobsAnswer, NewIdAnswer, SentInvitationQuery, SentInvitationRow, TalentFilterOptions, TalentJobOption, TalentJobQuery, TalentPlaceOption,
  TalentPlaceQuery, TalentProfile, TalentQuery, TalentRow,
} from '../types/Talent.types'

const route = (action: string) => apiPath('jobPortal', 'Talent', action)

/** Lists are sent as the same name repeated (`skillIds=1&skillIds=2`), the form ASP.NET Core binds. */
const REPEATED_PARAMS = { indexes: null }

/**
 * Talent Search and the invitations of the poster's unit (Job Portal API, `TalentController`, poster accounts only; the unit is the token account's,
 * PHASE.md JP7). Every read of a person re-checks the reach on the server: a person out of reach answers 404 "Profile not found.". The place picker
 * reads `Job/GetAudiencePlaces` and the job picker `Job/GetMyJobs`, the same actions as the job form and Applicants.
 */
export const talentService = {
  /** The filters: the place rule of the poster, the skills and the wanted types. */
  filters: async (): Promise<ApiResult<TalentFilterOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TalentFilterOptions>>(route('GetTalentFilters'))),

  /** One page of the places of one kind the poster may choose (the Where picker of a Diocese or Organization Poster). */
  places: async (query: TalentPlaceQuery): Promise<ApiResult<PagedResult<TalentPlaceOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TalentPlaceOption>>>(apiPath('jobPortal', 'Job', 'GetAudiencePlaces'), { params: query })),

  /** One page of the Open to Work adults in the unit's reach. */
  search: async (query: TalentQuery): Promise<ApiResult<PagedResult<TalentRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TalentRow>>>(route('SearchTalent'), { params: query, paramsSerializer: REPEATED_PARAMS })),

  /** The live profile of one person in reach (each opening is recorded on the server); 404 out of reach, 429 too many. */
  profile: async (id: number): Promise<ApiResult<TalentProfile>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<TalentProfile>>(route('GetTalentProfile'), { params: { id } })),

  /** The invite form: the person's name and one page of the unit's Open jobs with whether each can be chosen. */
  inviteJobs: async (query: InviteJobQuery): Promise<ApiResult<InviteJobsAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InviteJobsAnswer>>(route('GetInviteJobs'), { params: query })),

  /** Invites the person to apply for a job (201 with the new id); 404, 409, 422 or 429 with the API's message. */
  invite: async (input: InvitationInput): Promise<ApiResult<NewIdAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<NewIdAnswer | null>>(route('InviteToApply'), input)),

  /** One page of the unit's invitations. */
  sent: async (query: SentInvitationQuery): Promise<ApiResult<PagedResult<SentInvitationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SentInvitationRow>>>(route('GetSentInvitations'), { params: query })),

  /** Withdraws a Pending invitation (the id on the query); 404 another unit's, 409 no longer Pending. */
  withdraw: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('WithdrawInvitation'), undefined, { params: { id } })),

  /** The unit's jobs for the job picker of Sent Invitations (title search on the server). */
  jobs: async (query: TalentJobQuery): Promise<ApiResult<PagedResult<TalentJobOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TalentJobOption>>>(apiPath('jobPortal', 'Job', 'GetMyJobs'), { params: query })),
}
