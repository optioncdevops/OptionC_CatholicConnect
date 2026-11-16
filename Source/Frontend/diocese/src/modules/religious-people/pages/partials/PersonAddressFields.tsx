import { useCallback, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { FormGrid, FormSelect, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { idToText } from '@app/utilities/valueConvert'
import type { ReligiousPersonFormValues, ReligiousPersonOptions } from '../../types/ReligiousPerson.types'
import { RELIGIOUS_FIELD_LIMITS, RELIGIOUS_UNITED_STATES_ID } from '../../validators/ReligiousPerson.validator'

/** The field names of one address of the form. */
const NAMES = {
  physical: { line1: 'addressLine1', line2: 'addressLine2', city: 'city', state: 'stateId', country: 'countryId', zip: 'zipCode' },
  mailing: { line1: 'mailingAddressLine1', line2: 'mailingAddressLine2', city: 'mailingCity', state: 'mailingStateId', country: 'mailingCountryId', zip: 'mailingZipCode' },
} as const

export interface PersonAddressFieldsProps {
  control: Control<ReligiousPersonFormValues>
  setValue: UseFormSetValue<ReligiousPersonFormValues>
  options: ReligiousPersonOptions
  /** `physical` (the legacy Contact Details) or `mailing`: the field names and the id prefix. */
  kind: 'physical' | 'mailing'
}

/** The fields of one address of the person form: the lines, the city, the country, the state shown when the country has states, the zip code and the fax. */
export function PersonAddressFields({ control, setValue, options, kind }: PersonAddressFieldsProps) {
  //#region Hooks
  const prefix = kind === 'mailing' ? 'Mailing' : 'Physical'
  const names = NAMES[kind]
  const [countryId, stateId] = useWatch({ control, name: [names.country, names.state] })
  //#endregion

  //#region Functions
  const hasStates = options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false
  const countryStates = useMemo(() => options.states.filter((state) => idToText(state.countryId) === countryId), [options.states, countryId])
  const stateIsStale = !hasStates || !countryStates.some((state) => idToText(state.stateId) === stateId)
  const clearState = useCallback(() => { setValue(names.state, '', { shouldDirty: true }) }, [setValue, names.state])
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country has no states, or does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Render
  return (
    <FormGrid cols={4}>
      <FormTextField id={`txt${prefix}AddressLine1`} control={control} name={names.line1} label="Address Line 1" required placeholder="Enter address line 1" maxLength={RELIGIOUS_FIELD_LIMITS.address} />
      <FormTextField id={`txt${prefix}AddressLine2`} control={control} name={names.line2} label="Address Line 2" placeholder="Enter address line 2" maxLength={RELIGIOUS_FIELD_LIMITS.address} />
      <FormTextField id={`txt${prefix}City`} control={control} name={names.city} label="City" required placeholder="Enter city" maxLength={RELIGIOUS_FIELD_LIMITS.city} />
      <FormSelect id={`ddl${prefix}Country`} control={control} name={names.country} label="Country" required placeholder="Select country" options={options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
      <Show when={hasStates}>
        <FormSelect id={`ddl${prefix}State`} control={control} name={names.state} label="State" required placeholder="Select state" options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
      </Show>
      <FormTextField id={`txt${prefix}ZipCode`} control={control} name={names.zip} label="Zip Code" required placeholder="Enter zip code" maxLength={RELIGIOUS_FIELD_LIMITS.zip} inputFormat={countryId === RELIGIOUS_UNITED_STATES_ID ? 'zip' : undefined} />
      <FormTextField id={`txt${prefix}Fax`} control={control} name={kind === 'mailing' ? 'mailingFax' : 'fax'} label="Fax Number" type="tel" placeholder="Enter fax number" maxLength={RELIGIOUS_FIELD_LIMITS.phone} />
    </FormGrid>
  )
  //#endregion
}
