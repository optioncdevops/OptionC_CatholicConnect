import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { ResumeRenameInput, ResumeRow, ResumeUploadAnswer, ResumeUploadInput } from '../types/Resume.types'

const route = (action: string) => apiPath('jobPortal', 'Resume', action)

/**
 * The signed-in Job Seeker's résumé library (Job Portal API, `ResumeController`, Job Seeker accounts only; the account is the token's): the list (at most
 * five, so not paged), the upload (multipart), rename, set default, delete and the file itself (a résumé of another account answers 404).
 */
export const resumeService = {
  list: async (): Promise<ApiResult<ResumeRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ResumeRow[]>>(route('GetResumes'))),

  /** Uploads a file; the answer's data holds the new id (413 too large, 415 wrong type, 409 already five). */
  upload: async (input: ResumeUploadInput): Promise<ApiResult<ResumeUploadAnswer | null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<ResumeUploadAnswer | null>>(route('UploadResume'), toFormData({ file: input.file, name: input.name }))),

  rename: async (input: ResumeRenameInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('RenameResume'), input)),

  setDefault: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SetDefaultResume'), undefined, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(route('DeleteResume'), { params: { id } })),

  /** The résumé file as a `Blob` (the owner only). */
  file: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetResumeFile'), { params: { id }, responseType: 'blob' }),
}
