import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  StaffAccess,
  StaffAccessInput,
  StaffDetail,
  StaffImportCommitResult,
  StaffImportResult,
  StaffInput,
  StaffJobRoleOption,
  StaffPerson,
  StaffPersonQuery,
  StaffQuery,
  StaffRow,
  StaffUpdateInput,
} from '../types/Staff.types'

const route = (action: string) => apiPath('institution', 'Staff', action)
const importRoute = (action: string) => apiPath('institution', 'StaffImport', action)
const accessRoute = (action: string) => apiPath('institution', 'StaffAccess', action)

/**
 * Staff of the Institution portal (Institution API, controllers `Staff`, `StaffImport`, `StaffAccess`, feature 3; IN10, IN25, IN28, IN9). The list and the person picker
 * are paged and searched on the server (rule F-14). The institution is never sent: the API takes it from the token. Every method returns an `ApiResult` with the API's
 * message (rule F-11); the template is the one answer that is a file.
 */
export const staffService = {
  list: async (query: StaffQuery): Promise<ApiResult<PagedResult<StaffRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffRow>>>(route('GetStaffList'), { params: query })),

  get: async (id: number): Promise<ApiResult<StaffDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffDetail>>(route('GetStaff'), { params: { id } })),

  people: async (query: StaffPersonQuery): Promise<ApiResult<PagedResult<StaffPerson>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffPerson>>>(route('GetStaffPeople'), { params: query })),

  /** The active job roles of the institution (Job Roles feature, readable with the Staff right). */
  jobRoles: async (): Promise<ApiResult<StaffJobRoleOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffJobRoleOption[]>>(apiPath('institution', 'JobRole', 'GetJobRoleOptions'))),

  create: async (input: StaffInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveStaff'), input)),

  update: async (input: StaffUpdateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('UpdateStaff'), input)),

  end: async (id: number, dateTo: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('EndStaff'), { id, dateTo })),

  /** Switches Can Sign In on (account and invitation) or off; Admin only. */
  setSignIn: async (id: number, canSignIn: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetStaffSignIn'), { id, canSignIn })),

  /** Marks or unmarks the row as Admin; Admin only. */
  setAdmin: async (id: number, isPortalAdmin: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetStaffAdmin'), { id, isPortalAdmin })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteStaff'), { params: { id } })),

  access: async (staffId: number): Promise<ApiResult<StaffAccess>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffAccess>>(accessRoute('GetStaffAccess'), { params: { staffId } })),

  saveAccess: async (input: StaffAccessInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(accessRoute('SaveStaffAccess'), input)),

  /** The Excel template (the one answer that is a file, not an envelope). */
  importTemplate: async (): Promise<Blob> =>
    await httpClient.get<Blob>(importRoute('GetStaffTemplate'), { responseType: 'blob' }),

  importValidate: async (file: File): Promise<ApiResult<StaffImportResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportResult>>(importRoute('ValidateStaffImport'), toFormData({ file }))),

  importCommit: async (file: File): Promise<ApiResult<StaffImportCommitResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StaffImportCommitResult>>(importRoute('CommitStaffImport'), toFormData({ file }))),
}
