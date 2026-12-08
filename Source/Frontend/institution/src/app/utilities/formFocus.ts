/** The suffix FieldShell gives the id of a field's error line (`txtFirstName-error`). */
const ERROR_SUFFIX = '-error'

/**
 * Scrolls the first invalid field into the middle of the window and focuses it, so a refused submit on a long form shows the person where the
 * first error is. It looks for the error lines the shared form fields draw (`role="alert"`, id ending `-error`), inside the topmost dialog when
 * one is open, and returns `false` when no field shows an error (the caller then falls back to a toast). The errors are drawn after the submit
 * is refused, so call it a moment later (`notify.error` does).
 */
export const focusFirstInvalidField = (): boolean => {
  const dialogs = document.querySelectorAll('[role="dialog"]')
  const scope: ParentNode = dialogs.item(dialogs.length - 1) ?? document
  const message = scope.querySelector<HTMLElement>(`[role="alert"][id$="${ERROR_SUFFIX}"]`)
  if (!message) return false
  const field = document.getElementById(message.id.slice(0, -ERROR_SUFFIX.length))
  const target = field ?? message
  target.scrollIntoView({ block: 'center' })
  field?.focus({ preventScroll: true })
  return true
}
