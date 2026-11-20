import { createContext, useContext } from 'react'

/** True inside a `Form` with `readOnly`: every bound control reads it and disables itself. */
export const FormReadOnlyContext = createContext(false)

/** Whether the surrounding `Form` is view-only. */
export function useFormReadOnly(): boolean {
  return useContext(FormReadOnlyContext)
}
