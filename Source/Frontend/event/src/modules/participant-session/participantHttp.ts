import axios, { AxiosError, type AxiosInstance, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'
import { ApiError, type RequestConfig } from '@app/config/httpClient'
import { env } from '@app/config/env'
import { useParticipantSession } from './participantSessionStore'

/**
 * The HTTP client of the participant pages (sign-in, sign-up, bookings). It is the twin of the staff client of this app, with one difference: it
 * sends the participant token and a 401 signs the participant out, never the staff user. A service calls it; a page or hook never does.
 */
const REQUEST_TIMEOUT_MS = 30_000
const SAFE_RETRY_METHODS = new Set(['get', 'head', 'options'])
const RETRY_STATUSES = new Set([408, 500, 502, 503, 504])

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

const toApiError = (error: AxiosError): ApiError => {
  const { response } = error
  const timedOut = error.code === AxiosError.ETIMEDOUT || error.code === AxiosError.ECONNABORTED
  if (!response) return new ApiError(0, timedOut ? statusText(408) : 'Could not reach the server. Check the connection and try again.')
  const header: unknown = response.headers['x-correlation-id']
  return new ApiError(response.status, serverMessage(response.data) ?? statusText(response.status), response.data, typeof header === 'string' ? header : undefined)
}

const instance: AxiosInstance = axios.create({
  baseURL: env.apiBaseUrl.replace(/\/+$/, ''),
  timeout: REQUEST_TIMEOUT_MS,
  headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
})

instance.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  config.headers.set('X-Correlation-Id', correlationId())
  const token = useParticipantSession.getState().token
  if (token) config.headers.set('Authorization', `Bearer ${token}`)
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
  const apiError = toApiError(error)
  if (apiError.status === 401 && !config?.skipAuthRedirect) useParticipantSession.getState().logout()
  return Promise.reject(apiError)
})

/** The body of an answer; a 204 has none and gives `undefined`. */
const bodyOf = <T>(response: AxiosResponse<T>): T => (response.status === 204 ? (undefined as T) : response.data)

export const participantHttp = {
  get: async <T>(url: string, config?: RequestConfig) => bodyOf(await instance.get<T>(url, config)),
  post: async <T, D = unknown>(url: string, data?: D, config?: RequestConfig<D>) => bodyOf(await instance.post<T>(url, data, config)),
  put: async <T, D = unknown>(url: string, data?: D, config?: RequestConfig<D>) => bodyOf(await instance.put<T>(url, data, config)),
  delete: async <T>(url: string, config?: RequestConfig) => bodyOf(await instance.delete<T>(url, config)),
}
