import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  CongregationApprovalDecision,
  CongregationApprovalItem,
  CongregationApprovalQuery,
  CongregationPendingCount,
  CongregationPortalManaged,
  CongregationDocument,
  CongregationDocumentInput,
  CongregationDocumentQuery,
  CongregationHouseDetail,
  CongregationHouseFields,
  CongregationHouseOptions,
  CongregationHouseQuery,
  CongregationHouseSummary,
  CongregationLookupOption,
  CongregationParishFields,
  CongregationParishLink,
  CongregationParishOption,
  CongregationParishQuery,
  CongregationPresenceDetail,
  CongregationPresenceUpdateInput,
  CongregationListQuery,
  CongregationMasterOption,
  CongregationPresenceInput,
  CongregationPresenceSummary,
  CongregationProvinceOption,
  CongregationRequestInput,
  CongregationRequestSummary,
  CongregationMemberDetail,
  CongregationMemberFields,
  CongregationMemberPersonOption,
  CongregationMemberQuery,
  CongregationMemberSummary,
  CongregationFormationQuery,
  CongregationFormationSummary,
  CongregationMemberFormation,
  CongregationAbsence,
  CongregationAbsenceFields,
  CongregationAbsenceOptions,
  CongregationAbsenceQuery,
  CongregationAssignment,
  CongregationAssignmentFields,
  CongregationAssignmentOptions,
  CongregationAssignmentQuery,
  CongregationWorkDetail,
  CongregationWorkFields,
  CongregationWorkOptions,
  CongregationWorkQuery,
  CongregationWorkSummary,
} from '../types/Congregation.types'
import type { CongregationKindConfig } from '../utils/congregationUtils'

const route = (controller: string, action: string) => apiPath('diocese', controller, action)

/**
 * The congregations present in the signed-in user's diocese (Diocese API, `MenCongregation` / `WomenCongregation`) and the diocese's requests for a new congregation
 * (`MenCongregationRequest` / `WomenCongregationRequest`). The controller of the kind fixes the type; the diocese is the token's. Lists are paged, sorted and searched on the
 * server (rule F-14); every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const congregationService = {
  list: async (kind: CongregationKindConfig, query: CongregationListQuery): Promise<ApiResult<PagedResult<CongregationPresenceSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationPresenceSummary>>>(route(kind.controller, 'GetCongregations'), { params: query })),

  /** At most 20 active masters of the type not yet present in the diocese, whose name or abbreviation starts with `search`. */
  masterOptions: async (kind: CongregationKindConfig, search: string | undefined): Promise<ApiResult<CongregationMasterOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationMasterOption[]>>(route(kind.controller, 'GetMasterOptions'), { params: { search } })),

  provinceOptions: async (kind: CongregationKindConfig, congregationId: number): Promise<ApiResult<CongregationProvinceOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationProvinceOption[]>>(route(kind.controller, 'GetProvinceOptions'), { params: { congregationId } })),

  /** Adds a congregation of the master to the diocese; the answer's data is the new id. */
  create: async (kind: CongregationKindConfig, input: CongregationPresenceInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.controller, 'SaveCongregation'), input)),

  remove: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.controller, 'DeleteCongregation'), { params: { id } })),

  requests: async (kind: CongregationKindConfig, query: CongregationListQuery): Promise<ApiResult<PagedResult<CongregationRequestSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationRequestSummary>>>(route(kind.requestController, 'GetRequests'), { params: query })),

  /** Sends a request for a congregation that is not in the master; the answer's data is the new id. */
  createRequest: async (kind: CongregationKindConfig, input: CongregationRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.requestController, 'SaveRequest'), input)),

  withdrawRequest: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.requestController, 'WithdrawRequest'), { id })),

  /** One presence with the read-only master card and the counts of the tabs; another diocese's or type's presence is a 404. */
  get: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<CongregationPresenceDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationPresenceDetail>>(route(kind.controller, 'GetCongregation'), { params: { id } })),

  update: async (kind: CongregationKindConfig, input: CongregationPresenceUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.controller, 'UpdateCongregation'), input)),

  houses: async (kind: CongregationKindConfig, query: CongregationHouseQuery): Promise<ApiResult<PagedResult<CongregationHouseSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationHouseSummary>>>(route(kind.houseController, 'GetHouses'), { params: query })),

  house: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<CongregationHouseDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationHouseDetail>>(route(kind.houseController, 'GetHouse'), { params: { id } })),

  /** The active house types and the active houses of the presence. */
  houseOptions: async (kind: CongregationKindConfig, presenceId: number): Promise<ApiResult<CongregationHouseOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationHouseOptions>>(route(kind.houseController, 'GetHouseOptions'), { params: { presenceId } })),

  /** Adds a house; the answer's data is the new id. */
  createHouse: async (kind: CongregationKindConfig, presenceId: number, fields: CongregationHouseFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.houseController, 'SaveHouse'), { ...fields, presenceId })),

  updateHouse: async (kind: CongregationKindConfig, id: number, fields: CongregationHouseFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.houseController, 'UpdateHouse'), { ...fields, id })),

  removeHouse: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.houseController, 'DeleteHouse'), { params: { id } })),

  parishes: async (kind: CongregationKindConfig, query: CongregationParishQuery): Promise<ApiResult<PagedResult<CongregationParishLink>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationParishLink>>>(route(kind.parishController, 'GetParishes'), { params: query })),

  /** At most 20 parishes of the diocese whose name starts with `search`; with `presenceId`, the parishes it already links are left out. */
  parishOptions: async (kind: CongregationKindConfig, presenceId: number | undefined, search: string | undefined): Promise<ApiResult<CongregationParishOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationParishOption[]>>(route(kind.parishController, 'GetParishOptions'), { params: { presenceId, search } })),

  /** Links a parish; the answer's data is the new id. */
  createParish: async (kind: CongregationKindConfig, presenceId: number, parishId: number, fields: CongregationParishFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.parishController, 'SaveParish'), { ...fields, presenceId, parishId })),

  updateParish: async (kind: CongregationKindConfig, id: number, fields: CongregationParishFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.parishController, 'UpdateParish'), { ...fields, id })),

  endParish: async (kind: CongregationKindConfig, id: number, endedOn: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.parishController, 'EndParish'), { id, endedOn })),

  removeParish: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.parishController, 'DeleteParish'), { params: { id } })),

  documents: async (kind: CongregationKindConfig, query: CongregationDocumentQuery): Promise<ApiResult<PagedResult<CongregationDocument>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationDocument>>>(route(kind.documentController, 'GetDocuments'), { params: query })),

  documentTypes: async (kind: CongregationKindConfig): Promise<ApiResult<CongregationLookupOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationLookupOption[]>>(route(kind.documentController, 'GetDocumentTypeOptions'))),

  /** Uploads one document as multipart; the answer's data is the new id. */
  createDocument: async (kind: CongregationKindConfig, input: CongregationDocumentInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.documentController, 'SaveDocument'), toFormData({ ...input }))),

  removeDocument: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.documentController, 'DeleteDocument'), { params: { id } })),

  members: async (kind: CongregationKindConfig, query: CongregationMemberQuery): Promise<ApiResult<PagedResult<CongregationMemberSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationMemberSummary>>>(route(kind.memberController, 'GetMembers'), { params: query })),

  /** One member with the person summary; another diocese's or type's member is a 404. */
  member: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<CongregationMemberDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationMemberDetail>>(route(kind.memberController, 'GetMember'), { params: { id } })),

  /** At most 20 persons of the diocese of the menu's type who are not yet members and whose first or last name starts with `search`. */
  personOptions: async (kind: CongregationKindConfig, search: string | undefined): Promise<ApiResult<CongregationMemberPersonOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationMemberPersonOption[]>>(route(kind.memberController, 'GetPersonOptions'), { params: { search } })),

  /** Adds a person as a member (exactly one of `religiousPersonId` and `userId`); the answer's data is the new id. */
  createMember: async (kind: CongregationKindConfig, presenceId: number, person: { religiousPersonId: number | null; userId: number | null }, fields: CongregationMemberFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.memberController, 'SaveMember'), { ...fields, ...person, presenceId })),

  updateMember: async (kind: CongregationKindConfig, id: number, fields: CongregationMemberFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.memberController, 'UpdateMember'), { ...fields, id })),

  /** Unlinks a member; the person stays. */
  removeMember: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.memberController, 'DeleteMember'), { params: { id } })),

  /** A document as a file (it needs the bearer token, so a link cannot fetch it); another diocese's or type's document is a 404. */
  downloadDocument: async (kind: CongregationKindConfig, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route(kind.documentController, 'GetDocumentFile'), { params: { id }, responseType: 'blob' }),

  /** One page of the members in formation of a presence (status In Formation, or Active and neither perpetually professed nor ordained), with the current stage. */
  formation: async (kind: CongregationKindConfig, query: CongregationFormationQuery): Promise<ApiResult<PagedResult<CongregationFormationSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationFormationSummary>>>(route(kind.formationController, 'GetFormation'), { params: query })),

  /** The formation history of a member (read only); another diocese's or type's member is a 404. */
  memberFormation: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<CongregationMemberFormation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationMemberFormation>>(route(kind.formationController, 'GetMemberFormation'), { params: { id } })),

  /** The formation stages of the menu's type (men's stages with Diaconate on the Men menu, women's stages on the Women menu). */
  formationStages: async (kind: CongregationKindConfig): Promise<ApiResult<CongregationLookupOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationLookupOption[]>>(route(kind.formationController, 'GetFormationStageOptions'))),

  /** One page of the assignments of a presence (every member) or of one member, with the status the API derives on the server date. */
  assignments: async (kind: CongregationKindConfig, query: CongregationAssignmentQuery): Promise<ApiResult<PagedResult<CongregationAssignment>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationAssignment>>>(route(kind.assignmentController, 'GetAssignments'), { params: query })),

  /** The places (houses of the presence; at most 20 works, parish institutions or parishes of the diocese by name prefix), the roles of the kind and, for kind 6, the countries. */
  assignmentOptions: async (kind: CongregationKindConfig, presenceId: number, assignmentKind: number, search: string | undefined): Promise<ApiResult<CongregationAssignmentOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationAssignmentOptions>>(route(kind.assignmentController, 'GetTargetOptions'), { params: { presenceId, assignmentKind, search } })),

  /** Adds an assignment to a member; the answer's data is the new id. */
  createAssignment: async (kind: CongregationKindConfig, memberId: number, fields: CongregationAssignmentFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.assignmentController, 'SaveAssignment'), { ...fields, memberId })),

  updateAssignment: async (kind: CongregationKindConfig, id: number, fields: CongregationAssignmentFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.assignmentController, 'UpdateAssignment'), { ...fields, id })),

  endAssignment: async (kind: CongregationKindConfig, id: number, endDate: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.assignmentController, 'EndAssignment'), { id, endDate })),

  removeAssignment: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.assignmentController, 'DeleteAssignment'), { params: { id } })),

  /** One page of the absences of a presence (every member) or of one member, with the status and the abroad flag the API derives. */
  absences: async (kind: CongregationKindConfig, query: CongregationAbsenceQuery): Promise<ApiResult<PagedResult<CongregationAbsence>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationAbsence>>>(route(kind.absenceController, 'GetAbsences'), { params: query })),

  /** The purposes, the countries and the diocese's country (the default of the dialog). */
  absenceOptions: async (kind: CongregationKindConfig): Promise<ApiResult<CongregationAbsenceOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationAbsenceOptions>>(route(kind.absenceController, 'GetAbsenceOptions'))),

  /** Records an absence of a member; the answer's data is the new id. */
  createAbsence: async (kind: CongregationKindConfig, memberId: number, fields: CongregationAbsenceFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.absenceController, 'SaveAbsence'), { ...fields, memberId })),

  updateAbsence: async (kind: CongregationKindConfig, id: number, fields: CongregationAbsenceFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.absenceController, 'UpdateAbsence'), { ...fields, id })),

  recordReturn: async (kind: CongregationKindConfig, id: number, returnDate: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.absenceController, 'RecordReturn'), { id, returnDate })),

  removeAbsence: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.absenceController, 'DeleteAbsence'), { params: { id } })),

  /** One page of the works of a presence with the head the API derives (RC5). */
  works: async (kind: CongregationKindConfig, query: CongregationWorkQuery): Promise<ApiResult<PagedResult<CongregationWorkSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationWorkSummary>>>(route(kind.workController, 'GetWorks'), { params: query })),

  work: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<CongregationWorkDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationWorkDetail>>(route(kind.workController, 'GetWork'), { params: { id } })),

  /** The active work types and at most 20 active works of every congregation of the diocese whose name starts with `search`. */
  workOptions: async (kind: CongregationKindConfig, search: string | undefined): Promise<ApiResult<CongregationWorkOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationWorkOptions>>(route(kind.workController, 'GetWorkOptions'), { params: { search } })),

  /** Adds a work; the answer's data is the new id. */
  createWork: async (kind: CongregationKindConfig, presenceId: number, fields: CongregationWorkFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind.workController, 'SaveWork'), { ...fields, presenceId })),

  updateWork: async (kind: CongregationKindConfig, id: number, fields: CongregationWorkFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.workController, 'UpdateWork'), { ...fields, id })),

  removeWork: async (kind: CongregationKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind.workController, 'DeleteWork'), { params: { id } })),

  /** One page of the Approvals inbox (RC8): every congregation of the type, or one with `presenceId`. */
  approvals: async (kind: CongregationKindConfig, query: CongregationApprovalQuery): Promise<ApiResult<PagedResult<CongregationApprovalItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CongregationApprovalItem>>>(route(kind.approvalController, 'GetApprovals'), { params: query })),

  /** The pending items per congregation of the type (the Pending column of the list). */
  pendingCounts: async (kind: CongregationKindConfig): Promise<ApiResult<CongregationPendingCount[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationPendingCount[]>>(route(kind.approvalController, 'GetPendingCounts'))),

  /** The read-only switch of a congregation (RC20). */
  portalManaged: async (kind: CongregationKindConfig, presenceId: number): Promise<ApiResult<CongregationPortalManaged>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CongregationPortalManaged>>(route(kind.approvalController, 'GetPortalManaged'), { params: { presenceId } })),

  /** Approves a pending item with an optional note. */
  approve: async (kind: CongregationKindConfig, input: CongregationApprovalDecision): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.approvalController, 'ApproveItem'), input)),

  /** Declines a pending item with a note. */
  decline: async (kind: CongregationKindConfig, input: CongregationApprovalDecision): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind.approvalController, 'DeclineItem'), input)),
}