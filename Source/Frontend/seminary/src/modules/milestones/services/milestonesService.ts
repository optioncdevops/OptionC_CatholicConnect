import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CeremonyInput, DecisionInput, PetitionDetail, PetitionFactsInput, PetitionQuery, PetitionRow, SendToSponsorInput, VoteInput } from '../types/Milestones.types'

const route = (action: string) => apiPath('seminary', 'Milestone', action)

/** Milestones (`MilestoneController`): petitions, their facts, votes, Send To Sponsor, decisions and ceremonies. */
export const milestonesService = {
  list: async (query: PetitionQuery): Promise<ApiResult<PagedResult<PetitionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PetitionRow>>>(route('GetPetitions'), { params: query })),
  get: async (id: number): Promise<ApiResult<PetitionDetail>> => unwrapEnvelope(await httpClient.get<ApiResponse<PetitionDetail>>(route('GetPetition'), { params: { id } })),
  saveFacts: async (input: PetitionFactsInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SavePetitionDetails'), input)),
  openVoting: async (id: number): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('OpenPetitionVoting'), { id })),
  vote: async (input: VoteInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('VoteOnPetition'), input)),
  sendToSponsor: async (input: SendToSponsorInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SendPetitionToSponsor'), input)),
  recordDecision: async (input: DecisionInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RecordPetitionDecision'), input)),
  recordCeremony: async (input: CeremonyInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RecordCeremony'), input)),
}
