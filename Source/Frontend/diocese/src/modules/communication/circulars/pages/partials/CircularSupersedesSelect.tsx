import { useMemo, useState } from 'react'
import type { Control } from 'react-hook-form'
import { FormSelect } from '@app/components/formControls'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { emptyToUndefined, idToText } from '@app/utilities/valueConvert'
import { useCircularSupersedeOptions } from '../../hooks/useCircular'
import type { CircularFormValues } from '../../types/Circular.types'
import { supersedeOptionLabel } from '../../utils/circularUtils'

export interface CircularSupersedesSelectProps {
  control: Control<CircularFormValues>
  /** The circular being edited (left out of the answer), or undefined for a new one. */
  circularId: number | undefined
  /** The circular this one supersedes now (kept in the list while it is not in the answer). */
  current: { id: number; circularNumber: string } | undefined
  disabled: boolean
}

/**
 * Supersedes: a searchable select over the earlier circulars of the same owner (`GetSupersedeOptions`, number or title prefix, at most 20), searched on the server as the
 * user types. The server refuses a circular of another owner, itself or a cycle.
 */
export function CircularSupersedesSelect({ control, circularId, current, disabled }: CircularSupersedesSelectProps) {
  //#region Hooks
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const supersede = useCircularSupersedeOptions({ search: emptyToUndefined(debouncedSearch), excludeId: circularId }, !disabled)
  //#endregion

  //#region Functions
  const options = useMemo(() => {
    const list = (supersede.data ?? []).map((option) => ({ value: idToText(option.id), label: supersedeOptionLabel(option) }))
    if (current && !list.some((option) => option.value === idToText(current.id))) list.unshift({ value: idToText(current.id), label: supersedeOptionLabel({ circularNumber: current.circularNumber, title: '' }) })
    return list
  }, [supersede.data, current])
  //#endregion

  //#region Render
  return (
    <FormSelect
      control={control}
      id="ddlCircularSupersedes"
      name="supersedesId"
      label="Supersedes"
      hint="An earlier circular this one replaces; it will show as Superseded."
      placeholder="Select supersedes"
      options={options}
      onSearch={setSearch}
      loading={supersede.isFetching}
      disabled={disabled}
    />
  )
  //#endregion
}
