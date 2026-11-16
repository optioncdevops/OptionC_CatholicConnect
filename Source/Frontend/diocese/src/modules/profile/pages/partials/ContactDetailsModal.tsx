import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, Modal, PageSpinner, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useProfileOptions, useUpdateContact } from '../../hooks/useProfile'
import type { ContactFormValues, Profile, ProfileOptions } from '../../types/Profile.types'
import { toContactFormValues, toContactInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, contactSchema } from '../../validators/Profile.validator'

type ContactControl = ReturnType<typeof useForm<ContactFormValues>>['control']
type ContactSetValue = ReturnType<typeof useForm<ContactFormValues>>['setValue']

/** The field names, ids and labels of one address: the main address (no prefix) or the mailing address. */
const ADDRESS_FIELDS = {
  main: {
    line1: 'addressLine1', line2: 'addressLine2', city: 'city', state: 'stateId', zip: 'zipCode', country: 'countryId',
    idPrefix: '', labelPrefix: '', placeholderPrefix: '',
  },
  mailing: {
    line1: 'mailingAddressLine1', line2: 'mailingAddressLine2', city: 'mailingCity', state: 'mailingStateId', zip: 'mailingZipCode', country: 'mailingCountryId',
    idPrefix: 'Mailing', labelPrefix: 'Mailing ', placeholderPrefix: 'mailing ',
  },
} as const

interface AddressFieldsProps {
  control: ContactControl
  setValue: ContactSetValue
  options: ProfileOptions
  /** `main` or `mailing`: the field names, ids and labels. */
  kind: keyof typeof ADDRESS_FIELDS
}

/** The six fields of one address: the lines, the city, the country select, the state select shown when the country has states, and the zip code. */
function AddressFields({ control, setValue, options, kind }: AddressFieldsProps) {
  //#region Hooks
  const fields = ADDRESS_FIELDS[kind]
  const [countryId, stateId] = useWatch({ control, name: [fields.country, fields.state] })
  //#endregion

  //#region Functions
  const hasStates = options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false
  const countryStates = useMemo(() => options.states.filter((state) => idToText(state.countryId) === countryId), [options.states, countryId])
  const stateIsStale = !hasStates || !countryStates.some((state) => idToText(state.stateId) === stateId)
  const clearState = useCallback(() => { setValue(fields.state, '', { shouldDirty: true }) }, [setValue, fields.state])
  //#endregion

  //#region Effects
  // The chosen state is cleared when the chosen country has no states, or does not hold it (the API refuses the pair).
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Render
  return (
    <FormGrid cols={2}>
      <FormTextField id={`txt${fields.idPrefix}AddressLine1`} control={control} name={fields.line1} label={`${fields.labelPrefix}Address Line 1`} required placeholder={`Enter ${fields.placeholderPrefix}address line 1`} maxLength={PROFILE_FIELD_LIMITS.address} />
      <FormTextField id={`txt${fields.idPrefix}AddressLine2`} control={control} name={fields.line2} label={`${fields.labelPrefix}Address Line 2`} placeholder={`Enter ${fields.placeholderPrefix}address line 2`} maxLength={PROFILE_FIELD_LIMITS.address} />
      <FormTextField id={`txt${fields.idPrefix}City`} control={control} name={fields.city} label={`${fields.labelPrefix}City`} required placeholder={`Enter ${fields.placeholderPrefix}city`} maxLength={PROFILE_FIELD_LIMITS.city} />
      <FormSelect id={`ddl${fields.idPrefix}Country`} control={control} name={fields.country} label={`${fields.labelPrefix}Country`} required placeholder={`Select ${fields.placeholderPrefix}country`} options={options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
      <Show when={hasStates}>
        <FormSelect id={`ddl${fields.idPrefix}State`} control={control} name={fields.state} label={`${fields.labelPrefix}State`} required placeholder={`Select ${fields.placeholderPrefix}state`} options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
      </Show>
      <FormTextField id={`txt${fields.idPrefix}ZipCode`} control={control} name={fields.zip} label={`${fields.labelPrefix}Zip Code`} required placeholder="12345 or 12345-6789" inputFormat="zip" />
    </FormGrid>
  )
  //#endregion
}

interface ContactFormProps {
  profile: Profile
  options: ProfileOptions
  pageTitle: string
  onClose: () => void
}

/** The Contact Details form: the mobile number, the address, the "same as address" switch and the mailing address when it differs. A refused save stays in the form. */
function ContactForm({ profile, options, pageTitle, onClose }: ContactFormProps) {
  //#region Hooks
  const update = useUpdateContact()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const stateRequired = useCallback((countryId: string) => options.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [options.countries])
  const schema = useMemo(() => contactSchema(stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<ContactFormValues>({ resolver: zodResolver(schema), defaultValues: toContactFormValues(profile) })
  const same = useWatch({ control, name: 'mailingSameAsAddress' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ContactFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toContactInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ContactFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formContact" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtContactRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormTextField id="txtMobile" control={control} name="mobile" label="Mobile Number" type="tel" required autoFocus placeholder="(555) 555-5555" inputFormat="phone" />
      </FormGrid>
      <FormSection id="sectionAddress" title="Address">
        <AddressFields control={control} setValue={setValue} options={options} kind="main" />
      </FormSection>
      <FormSection id="sectionMailingAddress" title="Mailing Address">
        <FormSwitch id="chkMailingSameAsAddress" control={control} name="mailingSameAsAddress" label="Same As Address" />
        <Show when={!same}>
          <AddressFields control={control} setValue={setValue} options={options} kind="mailing" />
        </Show>
      </FormSection>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveContact" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelContact" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface ContactDetailsModalProps {
  profile: Profile
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Contact Details" (the legacy edit dialog of the profile): the countries and states are read when it opens; the form starts from the stored details. */
export function ContactDetailsModal({ profile, open, pageTitle, onClose }: ContactDetailsModalProps) {
  //#region Hooks
  const options = useProfileOptions(open)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgContact" open={open} onClose={onClose} title="Contact Details" size="lg">
      <Show when={options.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
      </Show>
      <Show when={options.data}>
        {options.data && <ContactForm key={profile.userId} profile={profile} options={options.data} pageTitle={pageTitle} onClose={onClose} />}
      </Show>
    </Modal>
  )
  //#endregion
}
