import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient, type RequestConfig } from '@app/config/httpClient'
import type {
  CategoryInput,
  DataRequestInput,
  DispositionInput,
  LegacyCategoryListPage,
  LegacyNewDataRequestPage,
  LegacyRequestListPage,
  LegacyRowsAffected,
  LegacySchoolListPage,
  LegacySubmissionsPage,
} from '../types/DataRequest.types'

/** The message of a cancelled request (the legacy API words a cancel as a delete). */
const CANCELLED_MESSAGE = 'Cancelled Successfully.'

/** The messages of an archived and of a restored request (the legacy API answers both with its save text). */
const ARCHIVED_MESSAGE = 'Archived Successfully.'
const RESTORED_MESSAGE = 'Restored Successfully.'

/** A route of the legacy `DataRequest` controller through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/DataRequest/{Action}`). */
const legacy = (action: string) => apiPath('diocese', 'Legacy/DataRequest', action)

/** A read of the legacy API: the answer as an `ApiResult`, or `null` data for a 204 with no body. */
const read = async <T>(url: string, config?: RequestConfig): Promise<ApiResult<T | null>> => {
  const body = await httpClient.get<ApiResponse<T | null> | undefined>(url, config)
  return body ? unwrapEnvelope(body) : { data: null, statusCode: 204, statusMessage: '' }
}

/** A legacy write that takes its ids on the query string and no body (`DeleteCategory`, `CancelDataRequest`, `CompleteDataRequest`). */
const writeByQuery = async (action: string, params: Record<string, number | boolean>): Promise<ApiResult<LegacyRowsAffected | null>> =>
  unwrapEnvelope(await httpClient.post<ApiResponse<LegacyRowsAffected | null>>(legacy(action), null, { params }))

/**
 * The Data Request pages' calls to the legacy school system. The Diocese API adds the diocese and the legacy user itself (`dioceseId`,
 * `siteLoginId`, also the `dioceseId` that GetSchoolList and GetArchivedRequestList bind from the query), so this service never sends them.
 * Every method returns an `ApiResult` with the API's message (rule F-11), except the file download. The legacy API pages nothing.
 */
export const dataRequestService = {
  /** The categories (the diocese's and the global one) with their active requests (legacy `DataRequest/GetCategoryList`). */
  categories: async (): Promise<ApiResult<LegacyCategoryListPage | null>> => read<LegacyCategoryListPage>(legacy('GetCategoryList')),

  /** The options of the request form: school types, request types, categories (legacy `DataRequest/GetNewDataRequestPage`). */
  formOptions: async (): Promise<ApiResult<LegacyNewDataRequestPage | null>> => read<LegacyNewDataRequestPage>(legacy('GetNewDataRequestPage')),

  /** The active requests, by due date (legacy `DataRequest/GetRequestList`). */
  requests: async (): Promise<ApiResult<LegacyRequestListPage | null>> => read<LegacyRequestListPage>(legacy('GetRequestList')),

  /** The submission status of every school of the diocese (legacy `DataRequest/GetSchoolList`). */
  schoolStatus: async (): Promise<ApiResult<LegacySchoolListPage | null>> => read<LegacySchoolListPage>(legacy('GetSchoolList')),

  /** The completed (archived) requests (legacy `DataRequest/GetArchivedRequestList`). */
  archive: async (): Promise<ApiResult<LegacyRequestListPage | null>> => read<LegacyRequestListPage>(legacy('GetArchivedRequestList')),

  /** One request, its counts and the latest submission of each school (legacy `DataRequest/GetSubmissionList`, every disposition: the page filters). */
  submissions: async (dataRequestId: number): Promise<ApiResult<LegacySubmissionsPage | null>> =>
    read<LegacySubmissionsPage>(legacy('GetSubmissionList'), { params: { dataRequestId } }),

  /** The file of one submission (legacy `DataRequest/DownloadSubmissionFile`): the file itself, not the envelope; a failure is a 404 with a plain text. */
  downloadSubmissionFile: async (submissionId: number): Promise<Blob> =>
    await httpClient.get<Blob>(legacy('DownloadSubmissionFile'), { params: { submissionId }, responseType: 'blob' }),

  /** Adds a category (legacy `DataRequest/InsertCategory`). */
  insertCategory: async (input: CategoryInput): Promise<ApiResult<LegacyRowsAffected | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LegacyRowsAffected | null>>(legacy('InsertCategory'), input)),

  /** Deletes one of the diocese's categories (legacy `DataRequest/DeleteCategory`; its requests stay). */
  deleteCategory: async (categoryId: number): Promise<ApiResult<LegacyRowsAffected | null>> => writeByQuery('DeleteCategory', { categoryId }),

  /** Adds (`dataRequestId` 0) or updates a request (legacy `DataRequest/SaveDataRequest`). */
  saveRequest: async (input: DataRequestInput): Promise<ApiResult<LegacyRowsAffected | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LegacyRowsAffected | null>>(legacy('SaveDataRequest'), input)),

  /**
   * Cancels (removes) a request, also one with submissions (legacy `DataRequest/CancelDataRequest`). The legacy API answers a cancel with its delete text
   * ("Deleted Successfully."), which this action replaces with the cancel wording when the call succeeded; any other answer is passed on unchanged.
   */
  cancelRequest: async (requestId: number): Promise<ApiResult<LegacyRowsAffected | null>> => {
    const result = await writeByQuery('CancelDataRequest', { requestId })
    return result.statusCode >= 200 && result.statusCode < 300 ? { ...result, statusMessage: CANCELLED_MESSAGE } : result
  },

  /** Completes and archives a request (`isComplete` true: schools can no longer submit) or reverses the archive (legacy `DataRequest/CompleteDataRequest`). A successful call shows the archive or restore wording instead of the legacy save text. */
  completeRequest: async (requestId: number, isComplete: boolean): Promise<ApiResult<LegacyRowsAffected | null>> => {
    const result = await writeByQuery('CompleteDataRequest', { requestId, isComplete })
    return result.statusCode >= 200 && result.statusCode < 300 ? { ...result, statusMessage: isComplete ? ARCHIVED_MESSAGE : RESTORED_MESSAGE } : result
  },

  /** Accepts, rejects or resets (pending) one submission (legacy `DataRequest/SaveSubmissionDisposition`). */
  saveDisposition: async (input: DispositionInput): Promise<ApiResult<LegacyRowsAffected | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LegacyRowsAffected | null>>(legacy('SaveSubmissionDisposition'), input)),
}
