import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Absence,
  AbsenceFields,
  AbsenceOptions,
  AbsenceQuery,
  Assignment,
  AssignmentFields,
  AssignmentOptions,
  AssignmentQuery,
  FormationQuery,
  FormationStageInput,
  FormationSummary,
  LookupOption,
  MemberDetail,
  MemberFields,
  MemberFormation,
  MemberHouseOptions,
  MemberQuery,
  MemberSummary,
  MemberTransfer,
  MemberTransferInput,
  PresenceOption,
} from '../types/Member.types'

const route = (controller: string, action: string) => apiPath('diocese', controller, action)

/** The largest page the API serves: the presences of one congregation within a province are far fewer. */
const PRESENCE_OPTION_PAGE_SIZE = 100

/**
 * The members of the congregation and what hangs on them (Diocese API, README 10.2): `PortalMember` (with Transfer, RC18), `PortalFormation`, `PortalAssignment`
 * (kinds 3 to 5 start Pending, RC19) and `PortalAbsence`. The scope comes from the token (RC17); lists are paged, sorted and searched on the server (rule F-14);
 * every method returns an `ApiResult` with the message of the API (rule F-11).
 */
export const memberService = {
  /** The dioceses of the scope for the Diocese filters and selects (`PortalPresence/GetPresences`, one page of the largest size). */
  presenceOptions: async (): Promise<ApiResult<PagedResult<PresenceOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PresenceOption>>>(route('PortalPresence', 'GetPresences'), { params: { pageNumber: 1, pageSize: PRESENCE_OPTION_PAGE_SIZE, sortBy: 'diocese' } })),

  /** The houses of a presence (every house of the scope without one) for the House filter (`PortalHouse/GetHouseOptions`). */
  houseOptions: async (presenceId: number | undefined): Promise<ApiResult<MemberHouseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberHouseOptions>>(route('PortalHouse', 'GetHouseOptions'), { params: { presenceId } })),

  members: async (query: MemberQuery): Promise<ApiResult<PagedResult<MemberSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MemberSummary>>>(route('PortalMember', 'GetMembers'), { params: query })),

  /** One member with the person; a member outside the scope is a 404. */
  member: async (id: number): Promise<ApiResult<MemberDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberDetail>>(route('PortalMember', 'GetMember'), { params: { id } })),

  /** Creates the religious person in the presence's diocese and the membership (RC18); the answer's data is the new member id. */
  createMember: async (presenceId: number, fields: MemberFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalMember', 'SaveMember'), { ...fields, presenceId })),

  updateMember: async (id: number, fields: MemberFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalMember', 'UpdateMember'), { ...fields, id })),

  removeMember: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('PortalMember', 'DeleteMember'), { params: { id } })),

  /** Moves a member to the congregation's presence in another diocese (the person row follows, open assignments in the old diocese end, a history row is kept). */
  transferMember: async (input: MemberTransferInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalMember', 'TransferMember'), input)),

  /** Every move of a member between dioceses, newest first. */
  transferHistory: async (memberId: number): Promise<ApiResult<MemberTransfer[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberTransfer[]>>(route('PortalMember', 'GetTransferHistory'), { params: { memberId } })),

  /** One page of the members in formation with the current stage. */
  formation: async (query: FormationQuery): Promise<ApiResult<PagedResult<FormationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FormationSummary>>>(route('PortalFormation', 'GetFormation'), { params: query })),

  /** The formation rows of a member in date order. */
  memberFormation: async (id: number): Promise<ApiResult<MemberFormation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MemberFormation>>(route('PortalFormation', 'GetMemberFormation'), { params: { id } })),

  /** The formation stages of the congregation's type (the men's with Diaconate, or the women's). */
  formationStages: async (): Promise<ApiResult<LookupOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LookupOption[]>>(route('PortalFormation', 'GetFormationStageOptions'))),

  /** Adds (`id` null) or changes a formation row of a member; the answer's data is the row id. */
  saveFormationStage: async (input: FormationStageInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalFormation', 'SaveMemberFormation'), input)),

  removeFormationStage: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('PortalFormation', 'DeleteMemberFormation'), { params: { id } })),

  /** One page of the assignments of the scope (or of a presence) or of one member, with the status and the approval the API derives. */
  assignments: async (query: AssignmentQuery): Promise<ApiResult<PagedResult<Assignment>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Assignment>>>(route('PortalAssignment', 'GetAssignments'), { params: query })),

  /** The places of a kind for the member's presence (houses, works; at most 20 parish institutions or parishes by name prefix), the roles and, for kind 6, the countries. */
  assignmentOptions: async (presenceId: number, assignmentKind: number, search: string | undefined): Promise<ApiResult<AssignmentOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AssignmentOptions>>(route('PortalAssignment', 'GetTargetOptions'), { params: { presenceId, assignmentKind, search } })),

  /** Adds an assignment to a member (kinds 3 to 5 start Pending); the answer's data is the new id. */
  createAssignment: async (memberId: number, fields: AssignmentFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalAssignment', 'SaveAssignment'), { ...fields, memberId })),

  updateAssignment: async (id: number, fields: AssignmentFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalAssignment', 'UpdateAssignment'), { ...fields, id })),

  endAssignment: async (id: number, endDate: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalAssignment', 'EndAssignment'), { id, endDate })),

  removeAssignment: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('PortalAssignment', 'DeleteAssignment'), { params: { id } })),

  /** One page of the absences of the scope (or of a presence) or of one member, with the status and the abroad flag the API derives. */
  absences: async (query: AbsenceQuery): Promise<ApiResult<PagedResult<Absence>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Absence>>>(route('PortalAbsence', 'GetAbsences'), { params: query })),

  /** The purposes, the countries and the country of the presence's diocese (the default of the dialog). */
  absenceOptions: async (presenceId: number | undefined): Promise<ApiResult<AbsenceOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AbsenceOptions>>(route('PortalAbsence', 'GetAbsenceOptions'), { params: { presenceId } })),

  /** Records an absence of a member; the answer's data is the new id. */
  createAbsence: async (memberId: number, fields: AbsenceFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalAbsence', 'SaveAbsence'), { ...fields, memberId })),

  updateAbsence: async (id: number, fields: AbsenceFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalAbsence', 'UpdateAbsence'), { ...fields, id })),

  recordReturn: async (id: number, returnDate: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalAbsence', 'RecordReturn'), { id, returnDate })),

  removeAbsence: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('PortalAbsence', 'DeleteAbsence'), { params: { id } })),
}
