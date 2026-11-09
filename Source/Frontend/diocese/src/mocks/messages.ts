import type { ApiResponse } from '@app/api/unwrapEnvelope'

/**
 * The texts the backend answers with (`CatholicConnect.Unified/MessageCatalog.cs`, `ErrorMessages`), so a mock answers exactly like the
 * API (rule F-11). Mock code and the component demo take their messages from here; no page or service writes a message of its own.
 */
export const API_MESSAGES = {
  dataRetrieved: 'Data Retrieved Successfully.',
  saved: 'Saved Successfully.',
  updated: 'Updated Successfully.',
  deleted: 'Deleted Successfully.',
  exist: 'Record Already Exists.',
  noRecordFound: 'No Record Found.',
  saveFailed: 'Failed To Save Record.',
  unauthorized: 'Unauthorized Access.',
  unknownError: 'An Unknown Error Occurred.',
} as const

/** The envelope status codes of the backend (`ErrorCodes`): Success 200, Created 201, Updated 202, Deleted 205. */
export const API_STATUS = { success: 200, created: 201, updated: 202, deleted: 205 } as const

/** A mock answer in the shape of the `ResultArgs` envelope. */
export const mockAnswer = <T>(resultData: T, statusMessage: string, statusCode: number = API_STATUS.success): ApiResponse<T> => ({ statusCode, statusMessage, resultData })
