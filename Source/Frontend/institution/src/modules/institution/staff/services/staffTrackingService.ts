import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  CredentialKind,
  CredentialTypeOption,
  ExitReasonOption,
  SafeEnvironmentInput,
  SafeEnvironmentRecord,
  SafeEnvironmentUpdateInput,
  StaffCredentialDetail,
  StaffCredentialInput,
  StaffCredentialQuery,
  StaffCredentialRow,
  StaffCredentialUpdateInput,
  StaffExitInput,
  StaffExitRecord,
  StaffExitUpdateInput,
  StaffRecognitionDetail,
  StaffRecognitionInput,
  StaffRecognitionQuery,
  StaffRecognitionRow,
  StaffRecognitionUpdateInput,
  StaffServiceRecord,
} from '../types/StaffTracking.types'

const safeRoute = (action: string) => apiPath('institution', 'SafeEnvironment', action)
const credentialRoute = (action: string) => apiPath('institution', 'StaffCredential', action)
const recognitionRoute = (action: string) => apiPath('institution', 'StaffRecognition', action)
const exitRoute = (action: string) => apiPath('institution', 'StaffExit', action)

/**
 * The staff tracking tabs of Staff Details (Institution API, phase IN5): `SafeEnvironment` (feature 11), `StaffCredential` (feature 12), `StaffRecognition` and
 * `StaffExit` (feature 3). A record belongs to the person, so any staff row of the person finds it. A save with a copy is a multipart form; the copy itself is a blob.
 * Every other method returns an `ApiResult` with the API's message (rule F-11). The institution is never sent: the API takes it from the token.
 */
export const staffTrackingService = {
  safeEnvironment: async (staffId: number): Promise<ApiResult<SafeEnvironmentRecord>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SafeEnvironmentRecord>>(safeRoute('GetSafeEnvironment'), { params: { staffId } })),

  safeEnvironmentFile: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(safeRoute('GetSafeEnvironmentFile'), { params: { id }, responseType: 'blob' }),

  saveSafeEnvironment: async (input: SafeEnvironmentInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(safeRoute('SaveSafeEnvironment'), toFormData({ ...input }))),

  updateSafeEnvironment: async (input: SafeEnvironmentUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(safeRoute('UpdateSafeEnvironment'), toFormData({ ...input }))),

  deleteSafeEnvironment: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(safeRoute('DeleteSafeEnvironment'), { params: { id } })),

  credentials: async (query: StaffCredentialQuery): Promise<ApiResult<PagedResult<StaffCredentialRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffCredentialRow>>>(credentialRoute('GetStaffCredentials'), { params: query })),

  credential: async (id: number): Promise<ApiResult<StaffCredentialDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffCredentialDetail>>(credentialRoute('GetStaffCredentialById'), { params: { id } })),

  credentialTypes: async (credentialKind: CredentialKind): Promise<ApiResult<CredentialTypeOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CredentialTypeOption[]>>(credentialRoute('GetCredentialTypes'), { params: { credentialKind } })),

  credentialFile: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(credentialRoute('GetStaffCredentialFile'), { params: { id }, responseType: 'blob' }),

  saveCredential: async (input: StaffCredentialInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(credentialRoute('SaveStaffCredential'), toFormData({ ...input }))),

  updateCredential: async (input: StaffCredentialUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(credentialRoute('UpdateStaffCredential'), toFormData({ ...input }))),

  deleteCredential: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(credentialRoute('DeleteStaffCredential'), { params: { id } })),

  serviceRecord: async (staffId: number): Promise<ApiResult<StaffServiceRecord>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffServiceRecord>>(recognitionRoute('GetServiceRecord'), { params: { staffId } })),

  recognitions: async (query: StaffRecognitionQuery): Promise<ApiResult<PagedResult<StaffRecognitionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StaffRecognitionRow>>>(recognitionRoute('GetStaffRecognitions'), { params: query })),

  recognition: async (id: number): Promise<ApiResult<StaffRecognitionDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffRecognitionDetail>>(recognitionRoute('GetStaffRecognitionById'), { params: { id } })),

  saveRecognition: async (input: StaffRecognitionInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(recognitionRoute('SaveStaffRecognition'), input)),

  updateRecognition: async (input: StaffRecognitionUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(recognitionRoute('UpdateStaffRecognition'), input)),

  deleteRecognition: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(recognitionRoute('DeleteStaffRecognition'), { params: { id } })),

  exit: async (staffId: number): Promise<ApiResult<StaffExitRecord>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StaffExitRecord>>(exitRoute('GetStaffExit'), { params: { staffId } })),

  exitReasons: async (): Promise<ApiResult<ExitReasonOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ExitReasonOption[]>>(exitRoute('GetExitReasons'))),

  /** Records the exit: the API ends every current row of the person and switches the login off. */
  saveExit: async (input: StaffExitInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(exitRoute('SaveStaffExit'), input)),

  updateExit: async (input: StaffExitUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(exitRoute('UpdateStaffExit'), input)),
}
