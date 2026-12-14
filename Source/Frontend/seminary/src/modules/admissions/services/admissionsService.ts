import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  AcceptInput, AdmissionLookups, ApplicationCounts, DocumentLink, ApplicationDetail, ApplicationInput, ApplicationQuery, ApplicationUpdateInput, ApplicationRow, ChecklistItemInput, DuplicateMatch, DuplicateQuery, ReturnInput,
} from '../types/Admissions.types'

const route = (action: string) => apiPath('seminary', 'Application', action)

/** Admissions (Seminary API, `ApplicationController`): applications sent by a sponsor (Send To Seminary) or added from paper, their checklist, Accept and Return. */
export const admissionsService = {
  list: async (query: ApplicationQuery): Promise<ApiResult<PagedResult<ApplicationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ApplicationRow>>>(route('GetApplications'), { params: query })),
  counts: async (): Promise<ApiResult<ApplicationCounts>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ApplicationCounts>>(route('GetApplicationCounts'))),
  get: async (id: number): Promise<ApiResult<ApplicationDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ApplicationDetail>>(route('GetApplication'), { params: { id } })),
  lookups: async (): Promise<ApiResult<AdmissionLookups>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AdmissionLookups>>(route('GetApplicationLookups'))),
  findDuplicates: async (query: DuplicateQuery): Promise<ApiResult<DuplicateMatch[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DuplicateMatch[]>>(route('GetApplicationDuplicates'), { params: query })),
  /** A signed, short-lived link to one paper (the API checks the Confidential Documents right and audits the read first); a refusal comes back as an error with the API's message. */
  documentLink: async (documentId: number): Promise<ApiResult<DocumentLink>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentLink>>(route('GetApplicationDocumentLink'), { params: { documentId } })),
  create: async (input: ApplicationInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveApplication'), input)),
  /** Edit Application: the details of an open application (the checklist, status and number stay). */
  update: async (input: ApplicationUpdateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('UpdateApplication'), input)),
  uploadDocument: async (itemId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<number>>(route('SaveApplicationDocument'), toFormData({ itemId, file }))),
  updateChecklist: async (input: ChecklistItemInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('UpdateChecklistItem'), input)),
  accept: async (input: AcceptInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(route('AcceptApplication'), input)),
  returnToSponsor: async (input: ReturnInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(route('ReturnApplication'), input)),
}
