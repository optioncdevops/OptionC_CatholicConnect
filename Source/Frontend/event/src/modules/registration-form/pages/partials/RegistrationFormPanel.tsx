import { useRef, useState } from 'react'
import { Save, X } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormActions } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, PageSpinner, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useRegistrationForm, useRegistrationSettings } from '../../hooks/useRegistration'
import type { RegistrationSectionHandle } from '../../types/Registration.types'
import { RegistrationFormEditor } from './RegistrationFormEditor'
import { RegistrationLockNotice } from './RegistrationLockNotice'
import { RegistrationSettingsForm } from './RegistrationSettingsForm'

export interface RegistrationFormPanelProps {
  /** The event whose registration form and settings are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Registration Form section of the Registration Setup page (feature 5): the registration form (custom questions) and the registration settings of one event, as two boxes one
 * under the other. Save and the question controls show only with Write, for an event that is not Completed; the form also needs the Registration Form module of the event on.
 * Both boxes are loaded and mounted together; one Save and one Cancel under both save the form and then the settings, and only the first box draws the required-field note.
 */
export function RegistrationFormPanel({ eventId, pageTitle }: RegistrationFormPanelProps) {
  //#region Hooks
  const access = useFeatureAccess('/registration-form')
  const formRef = useRef<RegistrationSectionHandle>(null)
  const settingsRef = useRef<RegistrationSectionHandle>(null)
  //#endregion

  //#region States
  const [isSaving, setIsSaving] = useState(false)
  const form = useRegistrationForm(eventId)
  const settings = useRegistrationSettings(eventId)
  //#endregion

  //#region Functions
  const canChangeForm = access.canWrite && form.data !== undefined && !form.data.isCompleted && form.data.isModuleEnabled
  const canChangeSettings = access.canWrite && settings.data !== undefined && !settings.data.isCompleted
  //#endregion

  //#region Handlers
  /** The one Save: the form first, then the settings; the settings are not saved when the form is refused. Each box shows its own toast. */
  const saveAll = async () => {
    setIsSaving(true)
    try {
      if (formRef.current && !(await formRef.current.save())) return
      await settingsRef.current?.save()
    } finally {
      setIsSaving(false)
    }
  }

  /** The one Cancel: leaves the page; the box that has an unsaved change asks first. */
  const cancel = () => {
    const target = settingsRef.current?.isDirty() === true ? settingsRef.current : formRef.current
    target?.requestLeave()
  }
  //#endregion

  //#region Render
  return (
    <Stack id="sectionRegistrationPanel" gap={4}>
      <Show when={settings.data?.isRegistrationEnabled === false}>
        <Alert tone="warning" title={pageTitle}>Registration is turned off, so the public event page cannot take bookings yet. Switch it on in Registration Settings below.</Alert>
      </Show>
      <Show when={form.isLoading || settings.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={form.error ?? settings.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(form.error ?? settings.error)}</Alert>
      </Show>
      {form.data && (
        <Stack gap={4}>
          <RegistrationLockNotice pageTitle={pageTitle} isCompleted={form.data.isCompleted} isModuleEnabled={form.data.isModuleEnabled} hasRegistrations={form.data.hasRegistrations} />
          <RegistrationFormEditor key={`${String(eventId)}-${String(form.dataUpdatedAt)}`} eventId={eventId} form={form.data} canChange={canChangeForm} handleRef={formRef} pageTitle={pageTitle} active />
        </Stack>
      )}
      {settings.data && (
        <Stack gap={4}>
          <RegistrationLockNotice pageTitle={pageTitle} isCompleted={settings.data.isCompleted} isModuleEnabled />
          <RegistrationSettingsForm key={`${String(eventId)}-${String(settings.dataUpdatedAt)}`} eventId={eventId} settings={settings.data} canChange={canChangeSettings} handleRef={settingsRef} pageTitle={pageTitle} active={false} />
        </Stack>
      )}
      <Show when={form.data && settings.data}>
        <FormActions variant="inline">
          <Show when={canChangeForm || canChangeSettings}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveRegistration" variant="primary" loading={isSaving} onClick={() => { void saveAll() }}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelRegistration" variant="outline" onClick={cancel} disabled={isSaving}>Cancel</Button>
        </FormActions>
      </Show>
    </Stack>
  )
  //#endregion
}
