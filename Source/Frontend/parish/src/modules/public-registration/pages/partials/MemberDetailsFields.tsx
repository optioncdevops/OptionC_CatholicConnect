import { useCallback, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { FormGrid, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { idToText } from '@app/utilities/valueConvert'
import type { PersonFormValues, RegistrationForm } from '../../types/PublicRegistration.types'
import { REGISTRATION_FIELD_LIMITS } from '../../validators/PublicRegistration.validator'
import type { PersonFieldOptions } from './PersonFields'

export interface MemberDetailsFieldsProps {
  control: Control<PersonFormValues>
  setValue: UseFormSetValue<PersonFormValues>
  form: RegistrationForm
  options: PersonFieldOptions
  /** Whether a country has states (the State select is shown and required). */
  stateRequired: (countryId: string) => boolean
}

/**
 * The fields the legacy member registration asked besides the person (P62): the member's own address (it becomes the address of the one-person family when the
 * parish approves the member without choosing a family, P61) and the study level, program, occupation and annual income. A chosen state is cleared when the
 * country changes, a chosen program when it is not of the chosen study level.
 */
export function MemberDetailsFields({ control, setValue, form, options, stateRequired }: MemberDetailsFieldsProps) {
  //#region Form
  const [countryId, stateId, studyLevelId, programId] = useWatch({ control, name: ['countryId', 'stateId', 'studyLevelId', 'programId'] })
  const hasStates = stateRequired(countryId)
  const countryStates = useMemo(() => form.states.filter((item) => idToText(item.countryId) === countryId), [form.states, countryId])
  const countryOptions = useMemo(() => form.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [form.countries])
  const levelPrograms = useMemo(() => options.programs.filter((program) => studyLevelId === '' || program.studyLevelId === '' || program.studyLevelId === studyLevelId), [options.programs, studyLevelId])
  //#endregion

  //#region Effects
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  const clearProgram = useCallback(() => { setValue('programId', '', { shouldDirty: true }) }, [setValue])
  useClearStaleValue(!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId), stateId !== '', clearState)
  useClearStaleValue(!levelPrograms.some((program) => program.value === programId), programId !== '', clearProgram)
  //#endregion

  //#region Render
  return (
    <>
      <FormSection id="sectionMemberAddress" title="Address">
        <FormGrid cols={1}>
          <FormTextField control={control} id="txtMemberAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={REGISTRATION_FIELD_LIMITS.address} />
          <FormTextField control={control} id="txtMemberAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={REGISTRATION_FIELD_LIMITS.address} />
          <FormTextField control={control} id="txtMemberCity" name="city" label="City" required placeholder="Enter city" maxLength={REGISTRATION_FIELD_LIMITS.city} />
          <FormSelect control={control} id="ddlMemberCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={countryOptions} />
          <Show when={hasStates}>
            <FormSelect control={control} id="ddlMemberState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
          </Show>
          <FormTextField control={control} id="txtMemberZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={REGISTRATION_FIELD_LIMITS.zip} />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionMemberProfile" title="Education And Work">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlStudyLevel" name="studyLevelId" label="Study Level" placeholder="Select study level" options={options.studyLevels} />
          <FormSelect control={control} id="ddlProgram" name="programId" label="Program" placeholder="Select program" options={levelPrograms.map((program) => ({ value: program.value, label: program.label }))} />
          <FormSelect control={control} id="ddlOccupation" name="occupationId" label="Occupation" placeholder="Select occupation" options={options.occupations} />
          <FormTextField control={control} id="txtAnnualIncome" name="annualIncome" label="Annual Income" type="number" placeholder="Enter annual income" />
        </FormGrid>
      </FormSection>
    </>
  )
  //#endregion
}
