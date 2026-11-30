import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormRadioGroup, FormRequiredNote, FormSection, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSurveyResponse, useSurveyFormData } from '../hooks/useSurveyForm'
import type { SurveyAnswerFormValues, SurveyFormData } from '../types/SurveyForm.types'
import { emptyAnswers, optionChoices, questionKey, surveyFormIdFromState, toSurveyResponseInput } from '../utils/surveyFormUtils'
import { SURVEY_ANSWER_LIMITS, SURVEY_FORM_FIELD_TYPE, surveyAnswerSchema } from '../validators/SurveyForm.validator'

const PAGE_TITLE = 'Survey Form'

interface AnswerFormProps {
  survey: SurveyFormData
  onDone: () => void
}

/** The questions of the survey as controls of their field type: a text area, a radio group or a checkbox group; required ones are marked. */
function AnswerForm({ survey, onDone }: AnswerFormProps) {
  //#region Hooks
  const save = useSaveSurveyResponse()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => surveyAnswerSchema(survey.questions), [survey.questions])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<SurveyAnswerFormValues>({ resolver: zodResolver(schema), defaultValues: emptyAnswers(survey.questions) })
  //#endregion

  //#region Handlers
  const onValid = async (values: SurveyAnswerFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toSurveyResponseInput(survey.id, survey.questions, values)))
      onDone()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SurveyAnswerFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSurveyAnswers" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
      <FormRequiredNote id="txtRequiredNote" />
      {survey.questions.map((question, index) => {
        const key = questionKey(question)
        return (
          <FormSection key={key} id={`sectionQuestion${index + 1}`} title={`Question ${index + 1}`}>
            <Show when={question.fieldType === SURVEY_FORM_FIELD_TYPE.text}>
              <FormTextarea control={control} id={`txtaAnswer${index + 1}`} name={`text.${key}`} label={question.questionText} required={question.isRequired} placeholder="Enter your answer" rows={3} maxLength={SURVEY_ANSWER_LIMITS.text} />
            </Show>
            <Show when={question.fieldType === SURVEY_FORM_FIELD_TYPE.single}>
              <FormRadioGroup control={control} id={`rdoAnswer${index + 1}`} name={`single.${key}`} legend={question.questionText} required={question.isRequired} options={optionChoices(question.options)} />
            </Show>
            <Show when={question.fieldType === SURVEY_FORM_FIELD_TYPE.multiple}>
              <FormCheckboxGroup control={control} id={`chkAnswer${index + 1}`} name={`multiple.${key}`} legend={question.questionText} required={question.isRequired} options={optionChoices(question.options)} />
            </Show>
          </FormSection>
        )
      })}
      <FormActions>
        <Button startIcon={<Icon as={Send} />} id="btnSendSurveyAnswers" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSurveyAnswers" variant="outline" onClick={onDone} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Answer a survey (`/answer-survey`, the survey id in `location.state`): the questions of an open survey; the answers are sent once and cannot be changed
 * (P71). A survey the user already answered shows when it was answered, without the form.
 */
export default function AnswerSurveyPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = surveyFormIdFromState(location.state)
  const survey = useSurveyFormData(id)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/survey-form') }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/survey-form" replace />
  if (survey.isLoading) return <PageSpinner />
  if (survey.error || !survey.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(survey.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={survey.data.name} description={survey.data.description ?? undefined} />
      <Show when={survey.data.answered}>
        <Stack gap={4}>
          <Alert tone="info" title={PAGE_TITLE}>
            <Text>{`You answered this survey on ${formatDate(survey.data.submittedAt)}. The answers cannot be changed.`}</Text>
          </Alert>
          <FormActions>
            <Button startIcon={<Icon as={X} />} id="btnBackToSurveys" variant="outline" onClick={goToList}>Back</Button>
          </FormActions>
        </Stack>
      </Show>
      <Show when={!survey.data.answered}>
        <AnswerForm key={survey.data.id} survey={survey.data} onDone={goToList} />
      </Show>
    </Stack>
  )
  //#endregion
}
