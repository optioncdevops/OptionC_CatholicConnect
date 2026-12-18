import axios, { AxiosError, type AxiosInstance, type AxiosRequestConfig, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'
import { env } from '@app/config/env'
import { readJsonBlob } from '@app/utilities/fileDownload'
import { getCfrSignOutTarget } from '@app/utilities/cfrSession'
import { setSessionNotice } from '@app/utilities/sessionNotice'
import { useSession } from '@app/stores/sessionStore'

/**
 * The one HTTP client of the app (axios). It calls the gateway (`VITE_API_BASE_URL`), sends the bearer token and a correlation id,
 * retries a safe request once on a network or server error, signs the user out on a 401 and turns every failure into an `ApiError`.
 * A service calls it; a page or hook never does. Every method returns the response body as it is: a backend action answers with the
 * `ResultArgs` envelope, which the service passes to `unwrapEnvelope`.
 */
const REQUEST_TIMEOUT_MS = 30_000
const SAFE_RETRY_METHODS = new Set(['get', 'head', 'options'])
const RETRY_STATUSES = new Set([408, 500, 502, 503, 504])

/** A failed call: the HTTP status (0 when it never reached the server), the server's body when there is one and its trace id. */
export class ApiError extends Error {
  status: number
  body?: unknown
  traceId?: string
  constructor(status: number, message: string, body?: unknown, traceId?: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.body = body
    this.traceId = traceId
  }
}

/** `skipAuthRedirect`: a 401 does not sign the user out. `skipRetry`: no retry. */
export type RequestConfig<D = unknown> = AxiosRequestConfig<D> & { skipAuthRedirect?: boolean; skipRetry?: boolean; /** Set by the client: the token this request was sent with (`null` for an anonymous call). */ sentToken?: string | null }

const correlationId = () => (typeof crypto.randomUUID === 'function' ? crypto.randomUUID() : `${Date.now()}-${Math.random().toString(16).slice(2)}`)
const sleep = (ms: number) => new Promise<void>((resolve) => { globalThis.setTimeout(resolve, ms) })

const STATUS_TEXT: Record<number, string> = {
  400: 'The request was not valid. Check the values and try again.',
  401: 'Your session has ended. Please sign in again.',
  403: 'You do not have permission to do this.',
  404: 'The record was not found.',
  408: 'The request took too long. Please try again.',
  409: 'This conflicts with a change made meanwhile. Refresh and try again.',
  422: 'Some values are not valid. Check them and try again.',
  502: 'The service is not available. Please try again in a few minutes.',
  503: 'The service is not available. Please try again later.',
  504: 'The server took too long to answer. Please try again.',
}
const statusText = (status: number) => STATUS_TEXT[status] ?? 'Something went wrong on the server. Please try again later.'

const serverMessage = (body: unknown): string | undefined => {
  if (typeof body !== 'object' || body === null) return undefined
  const { statusMessage, message } = body as { statusMessage?: unknown; message?: unknown }
  const text = statusMessage ?? message
  return typeof text === 'string' && text.trim() ? text : undefined
}

/** The error of a failed call; a refused download carries the API's envelope as a Blob, read back so its message is shown (rule F-11). */
const toApiError = async (error: AxiosError): Promise<ApiError> => {
  const { response } = error
  const timedOut = error.code === AxiosError.ETIMEDOUT || error.code === AxiosError.ECONNABORTED
  if (!response) return new ApiError(0, timedOut ? statusText(408) : 'Could not reach the server. Check the connection and try again.')
  const header: unknown = response.headers['x-correlation-id']
  const body = await readJsonBlob(response.data)
  return new ApiError(response.status, serverMessage(body) ?? statusText(response.status), body, typeof header === 'string' ? header : undefined)
}

/**
 * A 401 ends the session only when the request carried the token of the session that is still open. An anonymous call, a late answer that belongs to an earlier
 * session (after a sign-out or a new sign-in) and the second 401 of a session that has just ended are not a session expiry: the app is signed out once, the
 * notice is stored once, and a newer session is never signed out by an older request.
 */
const endsOpenSession = (sentToken: string | null | undefined) => Boolean(sentToken) && sentToken === useSession.getState().token

const instance: AxiosInstance = axios.create({
  baseURL: env.apiBaseUrl.replace(/\/+$/, ''),
  timeout: REQUEST_TIMEOUT_MS,
  headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
})

instance.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  config.headers.set('X-Correlation-Id', correlationId())
  const token = useSession.getState().token
  if (token) config.headers.set('Authorization', `Bearer ${token}`)
  ;(config as InternalAxiosRequestConfig & { sentToken?: string | null }).sentToken = token
  // A FormData body (a file upload) sets its own multipart content type with the boundary.
  if (config.data instanceof FormData) config.headers.delete('Content-Type')
  return config
})

instance.interceptors.response.use(undefined, async (error: unknown) => {
  if (!axios.isAxiosError(error)) return Promise.reject(new ApiError(0, 'Unexpected error while calling the server.'))
  const config = error.config as (RequestConfig & { retried?: boolean }) | undefined
  const retryable =
    config && !config.retried && !config.skipRetry && SAFE_RETRY_METHODS.has((config.method ?? 'get').toLowerCase()) && (!error.response || RETRY_STATUSES.has(error.response.status))
  if (config && retryable) {
    config.retried = true
    await sleep(300)
    return instance.request(config)
  }
  const apiError = await toApiError(error)
  if (apiError.status === 401 && !config?.skipAuthRedirect && endsOpenSession(config?.sentToken)) {
    const cfrLoginUrl = getCfrSignOutTarget()
    useSession.getState().logout('expired')
    setSessionNotice(apiError.message)
    if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl)
  }
  return Promise.reject(apiError)
})

/** The body of an answer; a 204 has none and gives `undefined`. */
const bodyOf = <T>(response: AxiosResponse<T>): T => (response.status === 204 ? (undefined as T) : response.data)

export const httpClient = {
  get: async <T>(url: string, config?: RequestConfig) => bodyOf(await instance.get<T>(url, config)),
  post: async <T, D = unknown>(url: string, data?: D, config?: RequestConfig<D>) => bodyOf(await instance.post<T>(url, data, config)),
  put: async <T, D = unknown>(url: string, data?: D, config?: RequestConfig<D>) => bodyOf(await instance.put<T>(url, data, config)),
  delete: async <T>(url: string, config?: RequestConfig) => bodyOf(await instance.delete<T>(url, config)),
  /** Sends a file (or several) as multipart form data. */
  upload: async <T>(url: string, formData: FormData, config?: RequestConfig<FormData>) => bodyOf(await instance.post<T>(url, formData, config)),
}
