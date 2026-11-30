import type { ApiResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'

/** How long the prototype "server" takes to answer, so the loaders of the pages are seen as they will be with the real API. */
const DELAY_MS = 250

const wait = () => new Promise<void>((resolve) => { window.setTimeout(resolve, DELAY_MS) })

/** A successful answer: the data with the API's status and message, the same `ApiResult` a real service returns (rule F-11). */
export async function ok<T>(data: T, statusMessage = 'Loaded Successfully.', statusCode = 200): Promise<ApiResult<T>> {
  await wait()
  return { data: structuredClone(data), statusCode, statusMessage }
}

/** A refused answer: an `ApiError` carrying the API's status and message, as the real `httpClient` throws it. */
export async function refuse(statusCode: number, statusMessage: string): Promise<never> {
  await wait()
  throw new ApiError(statusCode, statusMessage, { statusCode, statusMessage })
}
