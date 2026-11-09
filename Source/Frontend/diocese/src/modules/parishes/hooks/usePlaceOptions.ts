import { useEffect } from 'react'
import type { LookupOption, StateOption } from '@app/types/diocese'

/** A list of the API as select options (the id as text). */
export const asOptions = (list: LookupOption[]) => list.map((item) => ({ value: String(item.id), label: item.name }))

/**
 * The state options of the chosen country, and a state of another country cleared when the country changes (a state belongs to one
 * country; the API refuses the pair otherwise). Used by the parish and mission parish forms.
 */
export function useStateOptions(states: StateOption[] | undefined, countryId: string, stateId: string, clearState: () => void) {
  useEffect(() => {
    if (stateId && states && !states.some((state) => String(state.id) === stateId && String(state.countryId) === countryId)) clearState()
  }, [countryId, stateId, states, clearState])
  return asOptions((states ?? []).filter((state) => String(state.countryId) === countryId))
}
