import { createElement } from 'react'
import { toast } from 'sonner'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { isRequiredMessage } from '@app/utilities/formErrors'
import { focusFirstInvalidField } from '@app/utilities/formFocus'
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

const show = (type: ToastType, title: string, message: Messages, toastId?: string) => {
  const messages = typeof message === 'string' ? [message] : message
  const duration = DURATION[type]
  toast.custom((id) => createElement(ToastCard, { id, type, title, messages, duration }), { duration, id: toastId })
}

/** The first line of the toast of a refused submit with empty required fields; the lines under it name each field ("Event Name Is Required."), while each field itself says "This Field Is Required." (owner request 2026-11-24). */
const REQUIRED_SUBMIT_TOAST = 'Please Fill The Required Fields.'

/** The id of the one toast a refused submit may leave (a second refused submit replaces it). */
const INVALID_SUBMIT_TOAST = 'invalid-submit'

/**
 * A refused submit (client-side validation): every invalid field shows its own message (an empty required field says "This Field Is Required."), the page scrolls
 * to the first one and focuses it, and one toast without a page title says "Please Fill The Required Fields." when a required field is empty, then names every invalid
 * field with its own message ("Event Name Is Required.", a wrong format), once under a fixed id (owner request 2026-11-24; this copy differs from the other apps).
 */
const invalidSubmit = (messages: readonly string[]) => {
  toast.dismiss(INVALID_SUBMIT_TOAST)
  window.setTimeout(() => {
    focusFirstInvalidField()
    const named = [...new Set(messages)]
    const shown = messages.some(isRequiredMessage) ? [REQUIRED_SUBMIT_TOAST, ...named] : named
    if (shown.length > 0) show('error', '', shown, INVALID_SUBMIT_TOAST)
  }, 60)
}

/**
 * The one way to show a toast, so every message looks and times the same. A toast is the **page title** and the **API's message,
 * unchanged** (rule F-11): the UI writes no message text. `result` and `failure` pick the type from the status code. The card runs a
 * timeline down its bottom edge for the life of the toast.
 */
export const notify = {
  success: (title: string, message: Messages) => { show('success', title, message) },
  /**
   * One message is an error toast. A **list** is the refused submit of a form (`collectFieldErrorMessages`, rule F-21): the field errors are shown
   * inline, the page scrolls to and focuses the first invalid field and the list is toasted once (API outcomes use `result` and `failure`).
   */
  error: (title: string, message: Messages) => { if (typeof message === 'string') show('error', title, message); else invalidSubmit(message) },
  info: (title: string, message: Messages) => { show('info', title, message) },
  warning: (title: string, message: Messages) => { show('warning', title, message) },
  /** A successful call: the API's `statusMessage`, typed by its `statusCode`. */
  result: (title: string, result: Pick<ApiResult<unknown>, 'statusCode' | 'statusMessage'>) => { show(toastTypeOf(result.statusCode), title, result.statusMessage) },
  /** Closes every toast on screen (a toast of the page the visitor just left, such as a refused ticket choice, must not follow them to the next one). */
  dismissAll: () => { toast.dismiss() },
  /** A failed call: the API's message (or the transport error text), typed by the HTTP status. */
  failure: (title: string, error: unknown) => { show(error instanceof ApiError ? toastTypeOf(error.status) : 'error', title, errorMessage(error)) },
}
