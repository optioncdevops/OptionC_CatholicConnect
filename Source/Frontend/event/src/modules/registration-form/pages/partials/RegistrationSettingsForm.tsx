import { useEffect, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useSaveRegistrationSettings } from '../../hooks/useRegistration'
import type { RegistrationSettings, RegistrationSettingsFormValues } from '../../types/Registration.types'
import { defaultRegistrationPeriod, toSettingsFormValues, toSettingsInput } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, registrationSettingsSchema } from '../../validators/Registration.validator'

export interface RegistrationSettingsFormProps {
  eventId: number
  settings: RegistrationSettings
  /** False for a Read Only role or a Completed event: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** True while this section is on screen: only then does it draw the required-field note (both sections stay mounted, so it would show twice). */
  active: boolean
}

/**
 * The registration settings of the event: whether registration is open, its period (bounded by the end date of the event) and the most registrations
 * (0 is no limit). Turning registration off clears the period. The API checks every rule again.
 */
export function RegistrationSettingsForm({ eventId, settings, canChange, pageTitle, active }: RegistrationSettingsFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveRegistrationSettings()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, setValue, formState: { isSubmitting, isDirty } } = useForm<RegistrationSettingsFormValues>({
    resolver: zodResolver(registrationSettingsSchema(settings.eventEndDate)),
    defaultValues: toSettingsFormValues(settings),
  })
  const isEnabled = useWatch({ control, name: 'isRegistrationEnabled' })
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Effects
  // Switching registration on offers a period (today until the event starts) so the dates are not typed again; the organiser can change them.
  useEffect(() => {
    if (!isEnabled || getValues('startDate') !== '' || getValues('endDate') !== '') return
    const period = defaultRegistrationPeriod(settings)
    setValue('startDate', period.startDate, { shouldDirty: true })
    setValue('endDate', period.endDate, { shouldDirty: true })
  }, [isEnabled, settings, getValues, setValue])
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationSettingsFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toSettingsInput(values) }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationSettingsFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRegistrationSettings" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={active}>
        <FormRequiredNote id="txtRegistrationSettingsRequiredNote" />
      </Show>
      <FormSection id="sectionRegistrationSettings" title="Registration" description={`The event ends on ${formatDate(settings.eventEndDate)}: registration closes no later than that day.`}>
        <FormGrid cols={4}>
          <FormCheckbox control={control} id="chkRegistrationEnabled" name="isRegistrationEnabled" label="Enable Registration" autoFocus disabled={!canChange} />
          <Show when={isEnabled}>
            <FormTextField
              control={control}
              id="txtMaxRegistrations"
              name="maxRegistrations"
              label="Max Registration Count"
              type="number"
              required
              placeholder="Enter max registration count"
              hint="Zero is no limit; the places of the event still apply."
              min={REGISTRATION_FIELD_LIMITS.maxRegistrationsMin}
              max={REGISTRATION_FIELD_LIMITS.maxRegistrationsMax}
              step={REGISTRATION_FIELD_LIMITS.maxRegistrationsStep}
              disabled={!canChange}
            />
            <FormTextField control={control} id="dtpRegistrationStartDate" name="startDate" label="Registration Start Date" type="date" required placeholder="Select registration start date" max={settings.eventEndDate} disabled={!canChange} />
            <FormTextField control={control} id="dtpRegistrationEndDate" name="endDate" label="Registration End Date" type="date" required placeholder="Select registration end date" max={settings.eventEndDate} disabled={!canChange} />
          </Show>
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveRegistrationSettings" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelRegistrationSettings" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardRegistrationSettings" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
