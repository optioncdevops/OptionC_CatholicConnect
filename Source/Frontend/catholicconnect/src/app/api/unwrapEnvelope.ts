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

/** The `resultData` of an answer; a 204 with no body is "no record". */
export function unwrapEnvelope<T>(body: ApiResponse<T> | undefined): T {
  if (!body) throw new ApiError(404, 'No record found.')
  return body.resultData
}

/** The text to show for a failed call: the field errors of a 400, else the server's message, else `fallback`. */
export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    const body = error.body as Partial<ApiResponse<unknown>> | undefined
    if (body?.errors?.length) return body.errors.map((e) => e.message).join('\n')
    return body?.statusMessage || error.message || fallback
  }
  return error instanceof Error && error.message ? error.message : fallback
}
