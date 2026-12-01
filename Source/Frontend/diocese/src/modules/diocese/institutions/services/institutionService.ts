import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  InstitutionAdministrator,
  InstitutionDetail,
  InstitutionImportCommitResult,
  InstitutionImportResult,
  InstitutionInput,
  InstitutionOptions,
  InstitutionOwnerFields,
  InstitutionParishLink,
  InstitutionQuery,
  InstitutionSimilar,
  InstitutionSummary,
} from '../types/Institution.types'

const route = (action: string) => apiPath('diocese', 'Institution', action)
const parishRoute = (action: string) => apiPath('diocese', 'InstitutionParish', action)
const importRoute = (action: string) => apiPath('diocese', 'InstitutionImport', action)

/**
 * The institution register of the signed-in user's diocese (Diocese API, menu Institutions, feature 73; controllers `Institution`, `InstitutionParish` and `InstitutionImport`). The
 * diocese and the user come from the token; the server refuses a change to an institution the diocese does not own.
 */
export const institutionService = {
  list: async (query: InstitutionQuery): Promise<ApiResult<PagedResult<InstitutionSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<InstitutionSummary>>>(route('GetInstitutions'), { params: query })),

  get: async (id: number): Promise<ApiResult<InstitutionDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionDetail>>(route('GetInstitution'), { params: { id } })),

  options: async (): Promise<ApiResult<InstitutionOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionOptions>>(route('GetInstitutionOptions'))),

  similar: async (name: string, id: number | undefined): Promise<ApiResult<InstitutionSimilar[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionSimilar[]>>(route('GetSimilarInstitutions'), { params: { name, id } })),

  administrators: async (id: number): Promise<ApiResult<InstitutionAdministrator[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionAdministrator[]>>(route('GetInstitutionAdministrators'), { params: { id } })),

  create: async (input: InstitutionInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveInstitution'), input)),

  update: async (id: number, fields: InstitutionOwnerFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateInstitution'), { ...fields, id })),

  close: async (id: number, closedOn: string, closedReason: string | null): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CloseInstitution'), { id, closedOn, closedReason })),

  reopen: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReopenInstitution'), null, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteInstitution'), { params: { id } })),

  supportingParishes: async (institutionId: number): Promise<ApiResult<InstitutionParishLink[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<InstitutionParishLink[]>>(parishRoute('GetSupportingParishes'), { params: { institutionId } })),

  addSupportingParish: async (institutionId: number, parishId: number, startedOn: string, notes: string | null): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(parishRoute('SaveSupportingParish'), { institutionId, parishId, startedOn, notes })),

  endSupportingParish: async (id: number, endedOn: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(parishRoute('EndSupportingParish'), { id, endedOn })),

  removeSupportingParish: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(parishRoute('DeleteSupportingParish'), { params: { id } })),

  /** The Excel template (the one answer that is a file, not an envelope). */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetInstitutionTemplate'), { responseType: 'blob' }),

  importValidate: async (file: File): Promise<ApiResult<InstitutionImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<InstitutionImportResult>>(importRoute('ValidateInstitutionImport'), toFormData({ file }))),

  importCommit: async (file: File): Promise<ApiResult<InstitutionImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<InstitutionImportCommitResult>>(importRoute('CommitInstitutionImport'), toFormData({ file }))),
}
