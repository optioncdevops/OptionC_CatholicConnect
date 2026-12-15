import { useCallback, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { FormGrid, FormSelect, FormTextField, FormAddressLines } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { idToText } from '@app/utilities/valueConvert'
import type { PersonFormValues, RegistrationForm } from '../../types/PublicRegistration.types'
import { REGISTRATION_FIELD_LIMITS } from '../../validators/PublicRegistration.validator'
import type { PersonFieldOptions } from './PersonFields'

export interface MemberAddressFieldsProps {
  control: Control<PersonFormValues>
  setValue: UseFormSetValue<PersonFormValues>
  form: RegistrationForm
  /** Whether a country has states (the State select is shown and required). */
  stateRequired: (countryId: string) => boolean
}

/**
 * The member's own address of the member registration (P62; it becomes the address of the one-person family when the parish approves the member without
 * choosing a family, P61): the fields only, the member form wraps them in its Address section. A chosen state is cleared when the country changes.
 */
export function MemberAddressFields({ control, setValue, form, stateRequired }: MemberAddressFieldsProps) {
  //#region Form
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => form.states.filter((item) => idToText(item.countryId) === countryId), [form.states, countryId])
  const countryOptions = useMemo(() => form.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [form.countries])
  //#endregion

  //#region Effects
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId), stateId !== '', clearState)
  //#endregion

  //#region Render
  return (
    <FormGrid>
      <FormAddressLines control={control} id="txtaMemberAddress" name1="addressLine1" name2="addressLine2" label="Address" required maxLength={REGISTRATION_FIELD_LIMITS.address} />
      <FormTextField control={control} id="txtMemberCity" name="city" label="City" required placeholder="Enter city" maxLength={REGISTRATION_FIELD_LIMITS.city} />
      <FormSelect control={control} id="ddlMemberCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
      <Show when={hasStates}>
        <FormSelect control={control} id="ddlMemberState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
      </Show>
      <FormTextField control={control} id="txtMemberZipCode" name="zipCode" label="Zip Code" required inputFormat="zip" placeholder="Enter zip code" />
    </FormGrid>
  )
  //#endregion
}

export interface MemberProfileFieldsProps {
  control: Control<PersonFormValues>
  setValue: UseFormSetValue<PersonFormValues>
  options: PersonFieldOptions
}

/**
 * The study level, program, occupation and annual income of the member registration (P62), four across: the fields only, the member form wraps them in its
 * Education And Work section. A chosen program is cleared when it is not of the chosen study level.
 */
export function MemberProfileFields({ control, setValue, options }: MemberProfileFieldsProps) {
  //#region Form
  const [studyLevelId, programId] = useWatch({ control, name: ['studyLevelId', 'programId'] })
  const levelPrograms = useMemo(() => options.programs.filter((program) => studyLevelId === '' || program.studyLevelId === '' || program.studyLevelId === studyLevelId), [options.programs, studyLevelId])
  //#endregion

  //#region Effects
  const clearProgram = useCallback(() => { setValue('programId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!levelPrograms.some((program) => program.value === programId), programId !== '', clearProgram)
  //#endregion

  //#region Render
  return (
    <FormGrid cols={4}>
      <FormSelect control={control} id="ddlStudyLevel" name="studyLevelId" label="Study Level" placeholder="Select study level" options={options.studyLevels} />
      <FormSelect control={control} id="ddlProgram" name="programId" label="Program" placeholder="Select program" options={levelPrograms.map((program) => ({ value: program.value, label: program.label }))} />
      <FormSelect control={control} id="ddlOccupation" name="occupationId" label="Occupation" placeholder="Select occupation" options={options.occupations} />
      <FormTextField control={control} id="txtAnnualIncome" name="annualIncome" label="Annual Income" type="number" placeholder="Enter annual income" />
    </FormGrid>
  )
  //#endregion
}
