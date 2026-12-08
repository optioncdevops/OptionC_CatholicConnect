import type { FieldErrors, FieldValues } from 'react-hook-form'

/** The name of the entry that holds the DOM element of a field error; it is not an error and may point back into the page. */
const REF_KEY = 'ref'

/** Adds the message of `node` and, depth first, the messages of every error nested in it (a field array or a field group). */
const collect = (node: unknown, messages: string[], seen: WeakSet<object>): void => {
  if (typeof node !== 'object' || node === null || seen.has(node)) return
  seen.add(node)
  const message = (node as { message?: unknown }).message
  if (typeof message === 'string' && message !== '') messages.push(message)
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
