import { useEffect, useImperativeHandle, useState, type Ref } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormSwitch, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, ConfirmDialog } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useSaveRegistrationSettings } from '../../hooks/useRegistration'
import type { RegistrationSectionHandle, RegistrationSettings, RegistrationSettingsFormValues } from '../../types/Registration.types'
import { defaultRegistrationPeriod, toSettingsFormValues, toSettingsInput } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, registrationSettingsSchema } from '../../validators/Registration.validator'

export interface RegistrationSettingsFormProps {
  eventId: number
  settings: RegistrationSettings
  /** False for a Read Only role or a Completed event: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** True for the box that draws the required-field note (the other one does not, so it shows once). */
  active: boolean
  /** The page's hold on this box: its Save, its Cancel and its unsaved changes. */
  handleRef: Ref<RegistrationSectionHandle>
  /** True when the fields sit inside the registration form box (they are drawn with no form and no section of their own); the page still saves them through `handleRef`. */
  embedded?: boolean
}

/**
 * The registration settings of the event: whether registration is open, its period (bounded by the end date of the event) and the most registrations
 * (0 is no limit). Turning registration off clears the period. The API checks every rule again.
 */
export function RegistrationSettingsForm({ eventId, settings, canChange, pageTitle, active, handleRef, embedded }: RegistrationSettingsFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveRegistrationSettings()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, setValue, formState: { isDirty } } = useForm<RegistrationSettingsFormValues>({
    resolver: zodResolver(registrationSettingsSchema(settings.eventStartDate, settings.eventCapacity)),
    defaultValues: toSettingsFormValues(settings),
  })
  const [isEnabled, startDate, endDate] = useWatch({ control, name: ['isRegistrationEnabled', 'startDate', 'endDate'] })
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Effects
  // Switching registration on offers a period (today until the event starts) so the dates are not typed again; the organiser can change them.
  useEffect(() => {
    if (isEnabled && getValues('maxRegistrations') === 0 && settings.eventCapacity > 0) setValue('maxRegistrations', settings.eventCapacity, { shouldDirty: true })
    if (!isEnabled || getValues('startDate') !== '' || getValues('endDate') !== '') return
    const period = defaultRegistrationPeriod(settings)
    setValue('startDate', period.startDate, { shouldDirty: true })
    setValue('endDate', period.endDate, { shouldDirty: true })
  }, [isEnabled, settings, getValues, setValue])
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationSettingsFormValues): Promise<boolean> => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toSettingsInput(values) }))
      return true
    } catch (e) {
      setFormError(errorMessage(e))
      return false
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationSettingsFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  useImperativeHandle(handleRef, () => ({
    save: () => (canChange ? new Promise<boolean>((resolve) => { void handleSubmit((values) => onValid(values).then(resolve), (errors) => { onInvalid(errors); resolve(false) })() }) : Promise.resolve(true)),
    isDirty: () => isDirty,
    requestLeave: guard.requestLeave,
  }))
  //#endregion

  //#region Functions
  /** The fields of the box: the switch, the most registrations and the period; drawn alone (embedded) or in a section of their own. */
  const fields = (
    <>
      <FormGrid cols={4}>
        <FormSwitch control={control} id="chkRegistrationEnabled" name="isRegistrationEnabled" label="Enable Registration" disabled={!canChange} />
        <Show when={isEnabled}>
          <FormTextField
            control={control}
            id="txtMaxRegistrations"
            name="maxRegistrations"
            label="Max Registration Count"
            type="number"
            required
            placeholder="Enter max registration count"
            min={REGISTRATION_FIELD_LIMITS.maxRegistrationsOpenMin}
            max={settings.eventCapacity > 0 ? Math.min(settings.eventCapacity, REGISTRATION_FIELD_LIMITS.maxRegistrationsMax) : REGISTRATION_FIELD_LIMITS.maxRegistrationsMax}
            hint={settings.eventCapacity > 0 ? `Capacity Of The Event: ${String(settings.eventCapacity)}` : undefined}
            step={REGISTRATION_FIELD_LIMITS.maxRegistrationsStep}
            disabled={!canChange}
          />
          <FormTextField control={control} id="dtpRegistrationStartDate" name="startDate" label="Registration Start Date" type="date" required placeholder="Select registration start date" max={endDate !== '' && endDate < settings.eventStartDate ? endDate : settings.eventStartDate} disabled={!canChange} />
          <FormTextField control={control} id="dtpRegistrationEndDate" name="endDate" label="Registration End Date" type="date" required placeholder="Select registration end date" min={startDate !== '' ? startDate : undefined} max={settings.eventStartDate} disabled={!canChange} />
        </Show>
      </FormGrid>
    </>
  )
  //#endregion

  //#region Render
  if (embedded) {
    return (
      <>
        {formError && <Alert tone="danger" title={pageTitle}>{formError}</Alert>}
        {fields}
        <ConfirmDialog id="dlgDiscardRegistrationSettings" {...guard.dialogProps} />
      </>
    )
  }
  return (
    <Form id="formRegistrationSettings" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={active}>
        <FormRequiredNote id="txtRegistrationSettingsRequiredNote" />
      </Show>
      <FormSection id="sectionRegistrationSettings" title="Registration">
        {fields}
      </FormSection>
      <ConfirmDialog id="dlgDiscardRegistrationSettings" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
