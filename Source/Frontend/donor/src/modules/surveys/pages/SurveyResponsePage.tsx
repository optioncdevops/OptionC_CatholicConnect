import { useMemo, useState } from 'react'
import { ArrowLeft, ClipboardList, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { Fact, Grid, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMySurveyAnswers, useSaveSurveyAnswers, useSurveyForEvent } from '../hooks/useSurveys'
import type { SurveyAnswerFormValues } from '../types/Survey.types'
import { SURVEY_PATHS, liveSurvey, responseFromState, toAnswerFormValues, toAnswerSaveInput } from '../utils/surveyUtils'
import { surveyAnswerSchema } from '../validators/Survey.validator'
import { SurveyAnswerFields } from './partials/SurveyAnswerFields'

const PAGE_TITLE = 'Survey'

/**
 * Survey (`/survey-response`, Donor; `{ surveyId, eventId, readOnly }` in `location.state`; legacy `donor-survey`). Read only: the donor's
 * answers of the survey and event (the chosen options checked, removed questions marked). Otherwise the survey the event offers him, to answer
 * (only the answered questions are sent, at least one), with Save and Cancel.
 */
export default function SurveyResponsePage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const target = useMemo(() => responseFromState(routeState), [routeState])
  const readOnly = target?.readOnly !== false
  const answered = useMySurveyAnswers(target && readOnly ? { surveyId: target.surveyId, eventId: target.eventId } : undefined)
  const offered = useSurveyForEvent(target && !readOnly ? target.eventId : undefined)
  const save = useSaveSurveyAnswers()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const survey = readOnly ? answered.data : offered.data ? liveSurvey(offered.data) : offered.data
  const loadError = readOnly ? answered.error : offered.error
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SurveyAnswerFormValues>({
    resolver: zodResolver(surveyAnswerSchema),
    defaultValues: { answers: [] },
    values: survey ? toAnswerFormValues(survey) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleBack = () => { void navigate(SURVEY_PATHS.list) }

  const handleValid = async (values: SurveyAnswerFormValues) => {
    if (!survey) return
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toAnswerSaveInput(survey, values)))
      void navigate(SURVEY_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SurveyAnswerFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  if (!target) return <Navigate to={SURVEY_PATHS.list} replace />
  if (answered.isLoading || offered.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={loadError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(loadError)}</Alert>
      </Show>
      <Show when={!loadError && !survey}>
        <EmptyState
          icon={<Icon as={ClipboardList} size="lg" />}
          title="No Survey To Answer"
          description="This event offers no survey, or you have already answered it."
          action={<Button id="btnBackToSurveys" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>}
        />
      </Show>
      {survey && (
        <Form id="formSurveyResponse" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <SecondaryCard id="cardSurveyResponse" title={survey.surveyTitle}>
            <Stack gap={4}>
              <Grid cols={3}>
                <Fact id="txtSurveyEventName" label="Event Name" value={survey.eventName} />
              </Grid>
              <SurveyAnswerFields control={control} questions={survey.questions} readOnly={readOnly} />
            </Stack>
          </SecondaryCard>
          <FormActions>
            <Show
              when={readOnly}
              fallback={(
                <>
                  <Button id="btnSaveSurveyResponse" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
                  <Button id="btnCancelSurveyResponse" variant="outline" startIcon={<Icon as={X} />} onClick={handleBack}>Cancel</Button>
                </>
              )}
            >
              <Button id="btnBackSurveyResponse" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>
            </Show>
          </FormActions>
        </Form>
      )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
