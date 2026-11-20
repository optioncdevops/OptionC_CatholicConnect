import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { FileSaveInput, LegacyFileAccessPage, LegacyFileDetailsPage, LegacyFileListPage } from '../types/FileLibrary.types'

/** A legacy File Library route through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/FileLibrary/{Action}`). */
const route = (action: string) => apiPath('diocese', 'Legacy/FileLibrary', action)

/** The legacy details page reads `0` as "a new file" (only the two option lists). */
const NEW_FILE_ID = 0

/**
 * The diocese's File Library in the legacy school system (menu feature 54). The Diocese API adds the diocese and the legacy user from
 * the token (`dioceseId`, `siteLoginId`), so this service never sends them, and checks the right (Read/Write for a save or a delete).
 * Every method returns an `ApiResult` with the API's message (rule F-11), except `preview`, which is the file itself.
 */
export const fileLibraryService = {
  /** Every file of the diocese (legacy `FileLibrary/GetFileList`; `null` when there is none). The legacy API cannot page. */
  list: async (): Promise<ApiResult<LegacyFileListPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyFileListPage | null>>(route('GetFileList'))),

  /** One file and the Target Schools and Target Audience options (legacy `FileLibrary/GetFileDetails`; an add asks with id 0 for the options only). */
  details: async (id: number | undefined): Promise<ApiResult<LegacyFileDetailsPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyFileDetailsPage | null>>(route('GetFileDetails'), { params: { fileUploadId: id ?? NEW_FILE_ID } })),

  /** Who opened a file and when (legacy `FileLibrary/GetFileAccessLog`; `null` for a file that is not the diocese's). */
  accessLog: async (id: number): Promise<ApiResult<LegacyFileAccessPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyFileAccessPage | null>>(route('GetFileAccessLog'), { params: { fileUploadId: id } })),

  /**
   * Adds (`Id` 0, with the file) or updates a file's details (legacy `FileLibrary/SaveFile`), sent as multipart/form-data with the field
   * names the legacy `[FromForm] FileSave` binds and the file part `file`.
   */
  save: async (input: FileSaveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<null>>(route('SaveFile'), toFormData({ ...input }))),

  /** Deletes a file's record (legacy `FileLibrary/DeleteFile`). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteFile'), { params: { fileUploadId: id } })),

  /** The stored file itself, by its stored name (legacy `FileLibrary/PreviewFile`; a missing file is a 404 with the legacy message). */
  preview: async (fileName: string): Promise<Blob> =>
    await httpClient.get<Blob>(route('PreviewFile'), { params: { fileName }, responseType: 'blob' }),
}
