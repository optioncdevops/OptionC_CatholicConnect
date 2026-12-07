import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  AssignFormatorInput, FormationLookups, FormationQuery, FormationRow, ProposalCheck, ProposalRow, ProposeInput, SkipInput, SpiritualDirectorInput, YearLevelChange,
} from '../types/Formation.types'

const route = (action: string) => apiPath('seminary', 'Formation', action)

/** Formation (`FormationController`): the grid, stage proposals and approvals, Formators, spiritual directors and year levels. */
export const formationService = {
  lookups: async (): Promise<ApiResult<FormationLookups>> => unwrapEnvelope(await httpClient.get<ApiResponse<FormationLookups>>(route('GetFormationLookups'))),
  grid: async (query: FormationQuery): Promise<ApiResult<PagedResult<FormationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FormationRow>>>(route('GetFormation'), { params: query })),
  proposals: async (query: PageQuery): Promise<ApiResult<PagedResult<ProposalRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ProposalRow>>>(route('GetFormationProposals'), { params: query })),
  checks: async (seminarianId: number, stageId: number): Promise<ApiResult<ProposalCheck[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ProposalCheck[]>>(route('GetProposalChecks'), { params: { seminarianId, stageId } })),
  propose: async (input: ProposeInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ProposeStage'), input)),
  approve: async (id: number): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveProposal'), { id })),
  reject: async (id: number, reason: string): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectProposal'), { id, reason })),
  assignFormator: async (input: AssignFormatorInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('AssignFormator'), input)),
  saveSpiritualDirector: async (input: SpiritualDirectorInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveSpiritualDirector'), input)),
  saveYearLevels: async (changes: YearLevelChange[]): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveYearLevels'), { changes })),
  skipStage: async (input: SkipInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SkipStage'), input)),
}
