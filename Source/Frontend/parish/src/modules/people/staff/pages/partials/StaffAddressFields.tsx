import { useCallback, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { FormGrid, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { idToText } from '@app/utilities/valueConvert'
import type { StaffFormValues, StaffOptions } from '../../types/Staff.types'
import { STAFF_FIELD_LIMITS } from '../../validators/Staff.validator'

export interface StaffAddressFieldsProps {
  control: Control<StaffFormValues>
  setValue: UseFormSetValue<StaffFormValues>
  options: StaffOptions
  /** `mailing` or `physical`: the prefix of the field names and ids. */
  kind: 'mailing' | 'physical'
}

/** The six fields of one address of the staff form: the lines, the city, the country select, the state select shown when the country has states, and the zip code. */
export function StaffAddressFields({ control, setValue, options, kind }: StaffAddressFieldsProps) {
  //#region Hooks
  const prefix = kind === 'mailing' ? 'Mailing' : 'Physical'
  const countryName = kind === 'mailing' ? 'mailingCountryId' : 'physicalCountryId'
  const stateName = kind === 'mailing' ? 'mailingStateId' : 'physicalStateId'
  const [countryId, stateId] = useWatch({ control, name: [countryName, stateName] })
  //#endregion

  //#region Functions
  const hasStates = options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false
  const countryStates = useMemo(() => options.states.filter((state) => idToText(state.countryId) === countryId), [options.states, countryId])
  const stateIsStale = !hasStates || !countryStates.some((state) => idToText(state.stateId) === stateId)
  const clearState = useCallback(() => { setValue(stateName, '', { shouldDirty: true }) }, [setValue, stateName])
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country has no states, or does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Render
  return (
    <FormGrid cols={4} compact>
      <FormTextField id={`txta${prefix}AddressLine1`} control={control} name={kind === 'mailing' ? 'mailingAddressLine1' : 'physicalAddressLine1'} label="Address Line 1" required placeholder="Enter address line 1" maxLength={STAFF_FIELD_LIMITS.address} />
      <FormTextField id={`txta${prefix}AddressLine2`} control={control} name={kind === 'mailing' ? 'mailingAddressLine2' : 'physicalAddressLine2'} label="Address Line 2" placeholder="Enter address line 2" maxLength={STAFF_FIELD_LIMITS.address} />
      <FormTextField id={`txt${prefix}City`} control={control} name={kind === 'mailing' ? 'mailingCity' : 'physicalCity'} label="City" required placeholder="Enter city" maxLength={STAFF_FIELD_LIMITS.city} />
      <FormSelect id={`ddl${prefix}Country`} control={control} name={countryName} label="Country" required placeholder="Select country" options={options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
      <Show when={hasStates}>
        <FormSelect id={`ddl${prefix}State`} control={control} name={stateName} label="State" required placeholder="Select state" options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
      </Show>
      <FormTextField id={`txt${prefix}ZipCode`} control={control} name={kind === 'mailing' ? 'mailingZipCode' : 'physicalZipCode'} label="Zip Code" required inputFormat="zip" placeholder="Enter zip code" />
    </FormGrid>
  )
  //#endregion
}
