import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useFamilyProfileOptions, useUpdateFamilyProfile } from '../../hooks/useFamilyProfile'
import type { FamilyProfileFamily, FamilyProfileFormValues, FamilyProfileOptions } from '../../types/FamilyProfile.types'
import { toFamilyProfileFormValues, toFamilyProfileUpdateInput } from '../../utils/familyProfileUtils'
import { FAMILY_PROFILE_FIELD_LIMITS, familyProfileSchema } from '../../validators/FamilyProfile.validator'

interface AddressFieldsProps {
  control: ReturnType<typeof useForm<FamilyProfileFormValues>>['control']
  setValue: ReturnType<typeof useForm<FamilyProfileFormValues>>['setValue']
  options: FamilyProfileOptions
  /** `physical` or `mailing`: the field names and ids. */
  kind: 'physical' | 'mailing'
}

/** The fields of one address: the lines, the city, the country select, the state select shown when the country has states, and the zip code. */
function AddressFields({ control, setValue, options, kind }: AddressFieldsProps) {
  //#region Hooks
  const mailing = kind === 'mailing'
  const prefix = mailing ? 'Mailing' : ''
  const countryName = mailing ? 'mailingCountryId' : 'countryId'
  const stateName = mailing ? 'mailingStateId' : 'stateId'
  const [countryId, stateId] = useWatch({ control, name: [countryName, stateName] })
  //#endregion

  //#region Functions
  const hasStates = options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false
  const countryStates = useMemo(() => options.states.filter((state) => idToText(state.countryId) === countryId), [options.states, countryId])
  const countryOptions = useMemo(() => options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName })), [options.countries])
  const stateIsStale = !hasStates || !countryStates.some((state) => idToText(state.stateId) === stateId)
  const clearState = useCallback(() => { setValue(stateName, '', { shouldDirty: true }) }, [setValue, stateName])
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country has no states, or does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Render
  return (
    <FormGrid cols={2}>
      <FormAddressLines control={control} id={`txta${prefix}Address`} name1={mailing ? 'mailingAddressLine1' : 'addressLine1'} name2={mailing ? 'mailingAddressLine2' : 'addressLine2'} label={mailing ? 'Mailing Address' : 'Address'} required maxLength={FAMILY_PROFILE_FIELD_LIMITS.address} />
      <FormTextField control={control} id={`txt${prefix}City`} name={mailing ? 'mailingCity' : 'city'} label={mailing ? 'Mailing City' : 'City'} required placeholder={mailing ? 'Enter mailing city' : 'Enter city'} maxLength={FAMILY_PROFILE_FIELD_LIMITS.city} />
      <FormSelect control={control} id={`ddl${prefix}Country`} name={countryName} label={mailing ? 'Mailing Country' : 'Country'} required clearable={false} placeholder={mailing ? 'Select mailing country' : 'Select country'} options={countryOptions} />
      <Show when={hasStates}>
        <FormSelect control={control} id={`ddl${prefix}State`} name={stateName} label={mailing ? 'Mailing State' : 'State'} required clearable={false} placeholder={mailing ? 'Select mailing state' : 'Select state'} options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
      </Show>
      <FormTextField control={control} id={`txt${prefix}ZipCode`} name={mailing ? 'mailingZipCode' : 'zipCode'} label={mailing ? 'Mailing Zip Code' : 'Zip Code'} required inputFormat="zip" placeholder={mailing ? 'Enter mailing zip code' : 'Enter zip code'} />
    </FormGrid>
  )
  //#endregion
}

interface EditFamilyInfoFormProps {
  family: FamilyProfileFamily
  options: FamilyProfileOptions
  pageTitle: string
  onClose: () => void
}

/** The Edit Family Info form: the home phone, the e-mail, the physical address and the mailing address when it differs. A refused save stays in the form. */
function EditFamilyInfoForm({ family, options, pageTitle, onClose }: EditFamilyInfoFormProps) {
  //#region Hooks
  const update = useUpdateFamilyProfile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const stateRequired = useCallback((countryId: string) => options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [options.countries])
  const schema = useMemo(() => familyProfileSchema(stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<FamilyProfileFormValues>({ resolver: zodResolver(schema), defaultValues: toFamilyProfileFormValues(family) })
  const same = useWatch({ control, name: 'isMailingSameAsPhysical' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: FamilyProfileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toFamilyProfileUpdateInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FamilyProfileFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formEditFamilyInfo" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtEditFamilyInfoRequiredNote" placement="inline" />
      <FormSection id="sectionFamilyContact" title="Contact">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtEditHomePhone" name="homePhone" label="Home Phone" type="tel" required autoFocus inputFormat="phone" placeholder="Enter home phone" />
          <FormTextField control={control} id="txtEditFamilyEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={FAMILY_PROFILE_FIELD_LIMITS.email} autoComplete="off" />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionPhysicalAddress" title="Physical Address">
        <AddressFields control={control} setValue={setValue} options={options} kind="physical" />
      </FormSection>
      <FormSection id="sectionMailingAddress" title="Mailing Address">
        <FormCheckbox control={control} id="chkMailingSameAsPhysical" name="isMailingSameAsPhysical" label="Mailing Address Is The Same As The Physical Address" />
        <Show when={!same}>
          <AddressFields control={control} setValue={setValue} options={options} kind="mailing" />
        </Show>
      </FormSection>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveFamilyInfo" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFamilyInfo" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface EditFamilyInfoModalProps {
  family: FamilyProfileFamily
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Edit Family Info": the Head of Family's update of the family's contact and address (script 860); the countries and states are read when it opens. */
export function EditFamilyInfoModal({ family, open, pageTitle, onClose }: EditFamilyInfoModalProps) {
  //#region Hooks
  const options = useFamilyProfileOptions(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgEditFamilyInfo" open={open} onClose={onClose} title="Edit Family Info" size="lg">
      <Show when={options.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
      </Show>
      <Show when={options.data}>
        {options.data && <EditFamilyInfoForm key={family.id} family={family} options={options.data} pageTitle={pageTitle} onClose={onClose} />}
      </Show>
    </Modal>
  )
  //#endregion
}
