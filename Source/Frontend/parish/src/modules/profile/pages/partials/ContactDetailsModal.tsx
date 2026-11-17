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

interface AddressFieldsProps {
  control: ReturnType<typeof useForm<ContactFormValues>>['control']
  setValue: ReturnType<typeof useForm<ContactFormValues>>['setValue']
  options: ProfileOptions
  /** `mailing` or `physical`: the prefix of the field names and ids. */
  kind: 'mailing' | 'physical'
}

/** The six fields of one address: the country select, the state select shown when the country has states, the lines, the city and the zip code. */
function AddressFields({ control, setValue, options, kind }: AddressFieldsProps) {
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
    <FormGrid cols={2}>
      <FormTextField id={`txt${prefix}AddressLine1`} control={control} name={kind === 'mailing' ? 'mailingAddressLine1' : 'physicalAddressLine1'} label="Address Line 1" required placeholder="Enter address line 1" maxLength={PROFILE_FIELD_LIMITS.address} />
      <FormTextField id={`txt${prefix}AddressLine2`} control={control} name={kind === 'mailing' ? 'mailingAddressLine2' : 'physicalAddressLine2'} label="Address Line 2" placeholder="Enter address line 2" maxLength={PROFILE_FIELD_LIMITS.address} />
      <FormTextField id={`txt${prefix}City`} control={control} name={kind === 'mailing' ? 'mailingCity' : 'physicalCity'} label="City" required placeholder="Enter city" maxLength={PROFILE_FIELD_LIMITS.city} />
      <FormSelect id={`ddl${prefix}Country`} control={control} name={countryName} label="Country" required placeholder="Select country" options={options.countries.map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
      <Show when={hasStates}>
        <FormSelect id={`ddl${prefix}State`} control={control} name={stateName} label="State" required placeholder="Select state" options={countryStates.map((state) => ({ value: idToText(state.stateId), label: state.stateName }))} />
      </Show>
      <FormTextField id={`txt${prefix}ZipCode`} control={control} name={kind === 'mailing' ? 'mailingZipCode' : 'physicalZipCode'} label="Zip Code" required placeholder="Enter zip code" maxLength={PROFILE_FIELD_LIMITS.zip} />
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

/** The Contact Details form: the mobile number, the mailing address, the "same" switch and the physical address when it differs. A refused save stays in the form. */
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
  const same = useWatch({ control, name: 'isPhysicalSameAsMailing' })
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
        <FormTextField id="txtMobile" control={control} name="mobile" label="Mobile Number" type="tel" required autoFocus placeholder="Enter mobile number" maxLength={PROFILE_FIELD_LIMITS.phone} />
      </FormGrid>
      <FormSection id="sectionMailingAddress" title="Mailing Address">
        <AddressFields control={control} setValue={setValue} options={options} kind="mailing" />
      </FormSection>
      <FormSection id="sectionPhysicalAddress" title="Physical Address">
        <FormSwitch id="chkSameAsMailing" control={control} name="isPhysicalSameAsMailing" label="Same As Mailing Address" />
        <Show when={!same}>
          <AddressFields control={control} setValue={setValue} options={options} kind="physical" />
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
