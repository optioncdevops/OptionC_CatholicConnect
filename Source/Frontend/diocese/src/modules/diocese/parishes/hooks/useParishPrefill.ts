import { useEffect, useMemo } from 'react'
import type { ParishOptions } from '../types/Parish.types'
import { parishPrefillFromState, toPrefilledFormValues, type ParishPrefill } from '../utils/parishUtils'

/**
 * The new-parish form filled from the values the AI chat read from a table the person pasted (they arrive in `location.state.aiPrefill` when the person opens the page from the chat card). It is
 * `undefined` for an edit, when the state holds no values, and until the form lists are loaded (the deanery, priest, state and country are found in them by name).
 */
export function useParishPrefill(state: unknown, options: ParishOptions | undefined, isEdit: boolean): ParishPrefill | undefined {
  const prefill = useMemo(() => (isEdit ? undefined : parishPrefillFromState(state)), [isEdit, state])
  return useMemo(() => (prefill && options ? toPrefilledFormValues(prefill, options) : undefined), [prefill, options])
}

/**
 * Runs the form validation once when the filled form is ready, so every required field the chat could not fill shows its "Is Required" message and the person sees what is still to complete. Nothing is
 * saved by it.
 */
export function useValidateOnce(ready: boolean, validate: () => Promise<boolean>): void {
  useEffect(() => {
    if (ready) void validate()
  }, [ready, validate])
}
