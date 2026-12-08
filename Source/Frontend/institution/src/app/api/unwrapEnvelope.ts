import { ApiError } from '@app/config/httpClient'

/** One field error of a 400 answer. */
export interface ApiFieldError {
  field: string
  message: string
}

/** The `ResultArgs` envelope every backend action answers with. */
export interface ApiResponse<T> {
  statusCode: number
  statusMessage: string
  resultData: T
  errors?: ApiFieldError[]
  traceId?: string
}

/** What a service returns for a call: the data and the API's own status and message, so a toast can show the message unchanged (rule F-11). */
export interface ApiResult<T> {
  data: T
  statusCode: number
  statusMessage: string
}

/** A page of a server-side list. */
export interface PagedResult<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
}

/** Query of a server-side list. */
export interface PageQuery {
  pageNumber: number
  pageSize: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The answer of an action as an `ApiResult` (data + the API's message); a 204 with no body is "no record". */
export function unwrapEnvelope<T>(body: ApiResponse<T> | undefined): ApiResult<T> {
  if (!body) throw new ApiError(404, 'No Record Found.')
  return { data: body.resultData, statusCode: body.statusCode, statusMessage: body.statusMessage }
}

/** The text to show for a failed call: the field errors of a 400, else the server's message, else the transport error text. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    const body = error.body as Partial<ApiResponse<unknown>> | undefined
    if (body?.errors?.length) return body.errors.map((e) => e.message).join('\n')
    return body?.statusMessage || error.message
  }
  return error instanceof Error && error.message ? error.message : 'An Unknown Error Occurred.'
}
