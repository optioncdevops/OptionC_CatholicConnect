import { useMemo, useState } from 'react'
import { RotateCcw, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAISettingList, useResetAISetting, useResetAISettingList, useUpdateAISettings } from '../hooks/useAISettings'
import type { AISetting, AISettingFormValues } from '../types/AISetting.types'
import { AI_SETTING_PATHS, changedAISettings, groupAISettings, toFormValues } from '../utils/aiSettingUtils'
import { aiSettingSchema } from '../validators/AISetting.validator'
import { AISettingField } from './partials/AISettingField'

const PAGE_TITLE = 'AI Settings'

/** The settings of an empty list (before the first answer): the form has nothing to hold. */
const NO_SETTINGS: readonly AISetting[] = Object.freeze([])

/**
 * The AI Settings of the Acutis portal (menu "AI Settings", feature 27, staff only): the tuning values of the AI chat, kept in the database and common to every provider and key. One card per group, a
 * field per setting built from the metadata the API sends (type, limits, default, whether a value is stored, whether a change applies at once). A saved value beats appsettings, which beats the default.
 * The three security settings (allowed provider hosts, allowed reply hosts and the Anthropic address) stay in appsettings and are not shown.
 */
export default function AISettingsPage() {
  //#region Hooks
  const access = useFeatureAccess(AI_SETTING_PATHS.list)
  const settingList = useAISettingList()
  const update = useUpdateAISettings()
  const resetOne = useResetAISetting()
  const resetAll = useResetAISettingList()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [confirmingResetAll, setConfirmingResetAll] = useState(false)
  const [resettingCode, setResettingCode] = useState<string>()
  //#endregion

  //#region Form
  const settings = settingList.data ?? NO_SETTINGS
  const groups = useMemo(() => groupAISettings(settings), [settings])
  const schema = useMemo(() => aiSettingSchema(settings), [settings])
  const values = useMemo(() => (settingList.data ? toFormValues(settingList.data) : undefined), [settingList.data])
  const { control, handleSubmit, reset, resetField, formState: { isDirty, isSubmitting } } = useForm<AISettingFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {},
    values,
    resetOptions: { keepDirtyValues: true },
  })
  //#endregion

  //#region Handlers
  const handleValid = async (formValues: AISettingFormValues) => {
    setFormError(undefined)
    const changed = changedAISettings(settings, formValues)
    if (changed.length === 0) return
    try {
      notify.result(PAGE_TITLE, await update.mutateAsync({ settings: changed }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AISettingFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => {
    setFormError(undefined)
    reset(values)
  }

  const handleResetOne = async (code: string) => {
    setResettingCode(code)
    try {
      notify.result(PAGE_TITLE, await resetOne.mutateAsync(code))
      resetField(code)
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    } finally {
      setResettingCode(undefined)
    }
  }

  const handleResetAll = async () => {
    try {
      notify.result(PAGE_TITLE, await resetAll.mutateAsync())
      setConfirmingResetAll(false)
      setFormError(undefined)
      reset()
    } catch (e) {
      setConfirmingResetAll(false)
      notify.failure(PAGE_TITLE, e)
    }
  }
  //#endregion

  //#region Render
  if (settingList.isLoading) return <PageSpinner />
  if (settingList.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(settingList.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="The tuning values of the AI chat, kept in the database and common to every provider and key. A saved value beats appsettings, which beats the default."
        actions={access.canWrite ? (
          <Button id="btnResetAllAISettings" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setConfirmingResetAll(true) }}>Reset All To Defaults</Button>
        ) : undefined}
      />
      <Alert tone="info" title="Settings That Stay In Appsettings">
        The allowed provider hosts, the allowed reply hosts and the Anthropic address are security settings. Staff cannot change them from the database or from this page; only the deployment files do.
      </Alert>
      <Form id="formAISettings" readOnly={!access.canWrite} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        {groups.map((group) => (
          <FormSection key={group.name} id={`section${group.name.replaceAll(' ', '')}`} title={group.name}>
            <FormGrid cols={2}>
              {group.settings.map((setting) => (
                <AISettingField key={setting.code} setting={setting} control={control} canWrite={access.canWrite} resetting={resettingCode === setting.code} onReset={(code) => { void handleResetOne(code) }} />
              ))}
            </FormGrid>
          </FormSection>
        ))}
        <Show when={access.canWrite}>
          <FormActions>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAISettings" type="submit" variant="primary" loading={isSubmitting} disabled={!isDirty}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelAISettings" variant="outline" disabled={!isDirty} onClick={handleCancel}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
      <ConfirmDialog
        id="dlgResetAISettings"
        open={confirmingResetAll}
        title="Reset All To Defaults"
        message="Are you sure to reset every setting to its default? The values saved in the database are removed and the values of appsettings apply again."
        confirmLabel="Reset All"
        tone="warning"
        loading={resetAll.isPending}
        onConfirm={() => { void handleResetAll() }}
        onCancel={() => { setConfirmingResetAll(false) }}
      />
    </Stack>
  )
  //#endregion
}
