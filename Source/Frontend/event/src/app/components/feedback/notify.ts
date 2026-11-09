import { toast } from 'sonner'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'

export type ToastType = 'success' | 'info' | 'warning' | 'error'

/** The toast type of a status code: 2xx success, 4xx warning, 5xx and no answer (status 0) error, anything else info. */
export const toastTypeOf = (status: number): ToastType => {
  if (status >= 200 && status < 300) return 'success'
  if (status >= 400 && status < 500) return 'warning'
  if (status >= 500 || status === 0) return 'error'
  return 'info'
}

const show = (type: ToastType, title: string, message: string) => {
  if (type === 'error') toast.error(title, { description: message, duration: 8000 })
  else toast[type](title, { description: message })
}

/**
 * The one way to show a toast, so every message looks and times the same. A toast is the **page title** and the **API's message,
 * unchanged** (rule F-11): the UI writes no message text. `result` and `failure` pick the type from the status code.
 */
export const notify = {
  success: (title: string, message: string) => { show('success', title, message) },
  error: (title: string, message: string) => { show('error', title, message) },
  info: (title: string, message: string) => { show('info', title, message) },
  warning: (title: string, message: string) => { show('warning', title, message) },
  /** A successful call: the API's `statusMessage`, typed by its `statusCode`. */
  result: (title: string, result: Pick<ApiResult<unknown>, 'statusCode' | 'statusMessage'>) => { show(toastTypeOf(result.statusCode), title, result.statusMessage) },
  /** A failed call: the API's message (or the transport error text), typed by the HTTP status. */
  failure: (title: string, error: unknown) => { show(error instanceof ApiError ? toastTypeOf(error.status) : 'error', title, errorMessage(error)) },
}
