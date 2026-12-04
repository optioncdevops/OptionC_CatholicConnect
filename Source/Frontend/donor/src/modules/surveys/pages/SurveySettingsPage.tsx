import { useState } from 'react'
import { Save, X, Settings } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection } from '@app/components/form'
import { FormSwitch } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSurveySetting, useSurveySetting } from '../hooks/useSurveys'
import type { SurveySetting } from '../types/Survey.types'
import { SURVEY_PATHS, switchStateText } from '../utils/surveyUtils'
import { surveySettingSchema } from '../validators/Survey.validator'

const PAGE_TITLE = 'Survey Settings'

/**
 * Survey Settings (`/survey-settings`, Admin, menu 224 under Settings; legacy `survey-setting`): the organisation's two switches, Default
 * Survey and Event Survey; exactly one must be enabled (checked here as a preview and by the server). Save stores them; Cancel goes to the
 * dashboard (legacy).
 */
export default function SurveySettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SURVEY_PATHS.settings)
  const setting = useSurveySetting()
  const save = useSaveSurveySetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SurveySetting>({
    resolver: zodResolver(surveySettingSchema),
    defaultValues: { isDefaultEnabled: false, isEventEnabled: false },
    values: setting.data,
  })
  const isDefaultEnabled = useWatch({ control, name: 'isDefaultEnabled' })
  const isEventEnabled = useWatch({ control, name: 'isEventEnabled' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: SurveySetting) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(values))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SurveySetting>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(SURVEY_PATHS.dashboard) }
  //#endregion

  //#region Render
  if (setting.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={setting.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(setting.error)}</Alert>
      </Show>
      <Form id="formSurveySettings" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormSection id="sectionSurveySettings" icon={<Icon as={Settings} />} title="Survey">
          <FormGrid cols={3}>
            <FormSwitch id="chkDefaultSurvey" fieldAligned control={control} name="isDefaultEnabled" label="Default Survey" description={switchStateText(isDefaultEnabled)} disabled={!access.canWrite} />
            <FormSwitch id="chkEventSurvey" fieldAligned control={control} name="isEventEnabled" label="Event Survey" description={switchStateText(isEventEnabled)} disabled={!access.canWrite} />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveSurveySettings" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelSurveySettings" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
