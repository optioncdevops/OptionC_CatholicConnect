import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateSurvey, useSurvey, useUpdateSurvey } from '../hooks/useSurveys'
import type { SurveyFormValues } from '../types/Survey.types'
import { emptySurvey, surveyIdFromState, toSurveyFormValues, toSurveyInput, toSurveyUpdateInput } from '../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, surveySchema } from '../validators/Survey.validator'
import { SurveyQuestionsCard } from './partials/SurveyQuestionsCard'

const PAGE_TITLE = 'Survey Details'

/**
 * Add (`/add-survey`) and edit (`/edit-survey`, the id in `location.state`) a survey of the parish (legacy survey category and its questions): the name, the
 * description and the status, then, once saved, its questions in the Questions card. A saved add opens the edit form so the questions can be added; Cancel and
 * a saved edit return to the list.
 */
export default function SurveyFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/surveys')
  const isEdit = location.pathname === '/edit-survey'
  const id = isEdit ? surveyIdFromState(location.state) : undefined
  const existing = useSurvey(id)
  const create = useCreateSurvey()
  const update = useUpdateSurvey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toSurveyFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<SurveyFormValues>({
    resolver: zodResolver(surveySchema),
    defaultValues: emptySurvey(),
    values,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/surveys') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: SurveyFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toSurveyInput(v))
        notify.result(PAGE_TITLE, result)
        void navigate('/edit-survey', { state: { id: result.data }, replace: true })
      } else {
        notify.result(PAGE_TITLE, await update.mutateAsync(toSurveyUpdateInput(id, v)))
        goToList()
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SurveyFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/surveys" replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formSurvey" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionSurvey" title="Survey Details">
          <FormGrid>
            <FormTextField control={control} id="txtSurveyName" name="name" label="Survey Name" required autoFocus placeholder="Enter survey name" maxLength={SURVEY_FIELD_LIMITS.name} />
            <FormSwitch fieldAligned control={control} id="chkSurveyActive" name="isActive" label="Active" description="Only an active survey can be answered." />
            <FormSpan>
              <FormTextarea control={control} id="txtaSurveyDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={SURVEY_FIELD_LIMITS.description} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions variant="inline">
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveSurvey" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSurvey" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id !== undefined && existing.data}>
        <FormSection id="sectionQuestions" title="Questions" description={access.canWrite ? 'Each question is saved on its own.' : undefined}>
          <SurveyQuestionsCard surveyId={id ?? 0} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
