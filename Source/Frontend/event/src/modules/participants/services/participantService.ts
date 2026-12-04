import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ParticipantAccount, ParticipantQuery } from '../types/Participant.types'

const route = (action: string) => apiPath('event', 'ParticipantDirectory', action)

/**
 * Participants (Event API, `ParticipantDirectoryController`): the self-registered participant accounts that booked an event of the signed-in user's organization, read only.
 * The organization is never sent; no password comes back. The list is paged, sorted and searched on the server (rule F-14). The method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const participantService = {
  list: async (query: ParticipantQuery): Promise<ApiResult<PagedResult<ParticipantAccount>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParticipantAccount>>>(route('GetParticipants'), { params: query })),
}
