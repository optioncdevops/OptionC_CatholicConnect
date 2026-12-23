import { useMemo, useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveWorshipSetting, useWorshipSetting } from '../hooks/useWorshipPlanner'
import type { WorshipSettingFormValues } from '../types/WorshipPlanner.types'
import { toWorshipSettingFormValues, toWorshipSettingInput } from '../utils/worshipPlannerUtils'
import { worshipSettingSchema } from '../validators/WorshipPlanner.validator'
import { OfficeTimingsSection } from './partials/OfficeTimingsSection'

const PAGE_TITLE = 'Settings And Preferences'

/** The three panels of the page: the prefix of their field names and their title. */
const PANELS = [
  { prefix: 'weekday', id: 'Weekday', title: 'Week Days' },
  { prefix: 'sunday', id: 'Sunday', title: 'Sunday' },
  { prefix: 'special', id: 'Special', title: 'Special Or Festival Days' },
] as const

/**
 * Settings / Preferences (legacy `worship-settings`): the twelve default times of the parish (P48), which prefill the times of a new worship service and a new
 * rehearsal; every time is optional, an end after its start. Also the parish office timings (script 887), saved with the times and shown on My Parish Profile.
 */
export default function WorshipSettingsPage() {
  //#region Hooks
  const access = useFeatureAccess('/worship-settings')
  const setting = useWorshipSetting()
  const save = useSaveWorshipSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toWorshipSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<WorshipSettingFormValues>({
    resolver: zodResolver(worshipSettingSchema),
    defaultValues: toWorshipSettingFormValues(undefined),
    values,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: WorshipSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toWorshipSettingInput(v)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<WorshipSettingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (setting.isLoading) return <PageSpinner />
  if (setting.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(setting.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The default times prefill a new worship service and a new rehearsal; the office timings are shown to the members." />
      <Form id="formWorshipSettings" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        {PANELS.map((panel, index) => (
          <FormSection key={panel.prefix} id={`section${panel.id}Times`} title={panel.title}>
            <FormGrid cols={4}>
              <FormTextField control={control} id={`txt${panel.id}MassStartsAt`} name={`${panel.prefix}MassStartsAt`} label="Default Mass Start Time" type="time" placeholder="Select default mass start time" disabled={!access.canWrite} autoFocus={index === 0} />
              <FormTextField control={control} id={`txt${panel.id}MassEndsAt`} name={`${panel.prefix}MassEndsAt`} label="Default Mass End Time" type="time" placeholder="Select default mass end time" disabled={!access.canWrite} />
              <FormTextField control={control} id={`txt${panel.id}RehearsalStartsAt`} name={`${panel.prefix}RehearsalStartsAt`} label="Default Rehearsal Start Time" type="time" placeholder="Select default rehearsal start time" disabled={!access.canWrite} />
              <FormTextField control={control} id={`txt${panel.id}RehearsalEndsAt`} name={`${panel.prefix}RehearsalEndsAt`} label="Default Rehearsal End Time" type="time" placeholder="Select default rehearsal end time" disabled={!access.canWrite} />
            </FormGrid>
          </FormSection>
        ))}
        <OfficeTimingsSection control={control} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id="btnSaveWorshipSettings" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}