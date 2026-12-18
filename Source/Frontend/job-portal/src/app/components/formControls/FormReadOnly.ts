import { createContext, useContext } from 'react'

/** True inside a `Form` with `readOnly`: every bound control reads it and disables itself. */
export const FormReadOnlyContext = createContext(false)

/** What an empty field of a view-only form shows instead of its entry hint. */
export const READ_ONLY_PLACEHOLDER = '-'

/** Whether the surrounding `Form` is view-only. */
export function useFormReadOnly(): boolean {
  return useContext(FormReadOnlyContext)
}
