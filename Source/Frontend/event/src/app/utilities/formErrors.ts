import type { FieldErrors, FieldValues } from 'react-hook-form'

/** What an empty required field says under the control, whichever field it is (owner request 2026-11-24; this copy differs from the other apps). */
export const REQUIRED_FIELD_MESSAGE = 'This field is required.'

/**
 * The validators that cap a text write one message for the empty field and the too-long one (`First name is required and must be at most 50 characters.`). The control
 * has `maxLength` (rule F-17.2), so a person cannot type too much: that message in practice means the field is empty.
 */
const COMBINED_REQUIRED = /^(.+) is required and must be at most .+$/i

/** True for a message of the form `{Field} is required.` or the combined one above: the validators name the field, the person sees the one standard text under the control. */
export const isRequiredMessage = (text: string): boolean => / is required\.$/i.test(text) || COMBINED_REQUIRED.test(text)

/** The short, field-naming form of a required message (`First name is required.`) for the toast: the combined message loses its length rule; any other text is unchanged. */
export const namedRequiredMessage = (text: string): string => {
  const match = COMBINED_REQUIRED.exec(text)
  return match ? `${match[1] ?? ''} is required.` : text
}

/** The text a field shows for its error: the standard required text for a `{Field} is required.` message, any other message unchanged; `undefined` stays `undefined`. */
export const displayFieldError = (text: string | undefined): string | undefined => (text !== undefined && isRequiredMessage(text) ? REQUIRED_FIELD_MESSAGE : text)

/** The name of the entry that holds the DOM element of a field error; it is not an error and may point back into the page. */
const REF_KEY = 'ref'

/** Adds the message of `node` and, depth first, the messages of every error nested in it (a field array or a field group). */
const collect = (node: unknown, messages: string[], seen: WeakSet<object>): void => {
  if (typeof node !== 'object' || node === null || seen.has(node)) return
  seen.add(node)
  const message = (node as { message?: unknown }).message
  if (typeof message === 'string' && message !== '') messages.push(namedRequiredMessage(message))
  for (const [key, child] of Object.entries(node)) if (key !== REF_KEY) collect(child, messages, seen)
}

/**
 * The messages of the invalid fields of a react-hook-form submit, in field order, nested errors flattened, for the one error toast of a
 * refused submit (rule F-21). An entry without a text message is left out; an empty or missing `errors` gives an empty list. Never throws.
 */
export const collectFieldErrorMessages = <TValues extends FieldValues>(errors: FieldErrors<TValues> | null | undefined): string[] => {
  const messages: string[] = []
  collect(errors, messages, new WeakSet<object>())
  return messages
}
