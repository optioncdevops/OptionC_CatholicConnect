import { createElement } from 'react'
import { toast } from 'sonner'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { ToastCard, type ToastType } from './ToastCard'

export type { ToastType }

/** The toast type of a status code: 2xx success, 4xx warning, 5xx and no answer (status 0) error, anything else info. */
export const toastTypeOf = (status: number): ToastType => {
  if (status >= 200 && status < 300) return 'success'
  if (status >= 400 && status < 500) return 'warning'
  if (status >= 500 || status === 0) return 'error'
  return 'info'
}

/** How long each type stays, in milliseconds: a problem stays longer than a confirmation. */
const DURATION: Record<ToastType, number> = { success: 4000, info: 4000, warning: 6000, error: 8000 }

/** One message, or the list of messages of a refused submit (each is shown on its own line). */
type Messages = string | readonly string[]

const show = (type: ToastType, title: string, message: Messages) => {
  const messages = typeof message === 'string' ? [message] : message
  const duration = DURATION[type]
  toast.custom((id) => createElement(ToastCard, { id, type, title, messages, duration }), { duration })
}

/**
 * The one way to show a toast, so every message looks and times the same. A toast is the **page title** and the **API's message,
 * unchanged** (rule F-11): the UI writes no message text. `result` and `failure` pick the type from the status code. The card runs a
 * timeline down its bottom edge for the life of the toast.
 */
export const notify = {
  success: (title: string, message: Messages) => { show('success', title, message) },
  /** A refused submit passes the list of field messages: each one is a line of the toast. */
  error: (title: string, message: Messages) => { show('error', title, message) },
  info: (title: string, message: Messages) => { show('info', title, message) },
  warning: (title: string, message: Messages) => { show('warning', title, message) },
  /** A successful call: the API's `statusMessage`, typed by its `statusCode`. */
  result: (title: string, result: Pick<ApiResult<unknown>, 'statusCode' | 'statusMessage'>) => { show(toastTypeOf(result.statusCode), title, result.statusMessage) },
  /** A failed call: the API's message (or the transport error text), typed by the HTTP status. */
  failure: (title: string, error: unknown) => { show(error instanceof ApiError ? toastTypeOf(error.status) : 'error', title, errorMessage(error)) },
}
