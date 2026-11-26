import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMySurveyImage, useSaveMySurvey } from '../../hooks/useParticipantSurveys'
import type { MySurvey, MySurveysState, SurveyFormValues } from '../../types/ParticipantSurvey.types'
import { hasAnswers, toFormValues, toInput } from '../../utils/participantSurveyUtils'
import { surveyAnswersSchema } from '../../validators/ParticipantSurvey.validator'
import { SurveyQuestionField } from './SurveyQuestionField'

export interface SurveyAnswerFormProps {
  bookingId: number
  /** The survey with the participant's own answers (filled once answered). */
  survey: MySurvey
  /** True when the list showed the survey as answered: the form is read only even before the answers are read. */
  isAnswered: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The answer form of one survey of a booking: one control per question, answered once. Once answered the form is read only and shows the
 * participant's own answers; there is no second answer (the API answers 409). A saved answer returns to the surveys of the booking. The API
 * checks every rule again.
 */
export function SurveyAnswerForm({ bookingId, survey, isAnswered, pageTitle }: SurveyAnswerFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveMySurvey()
  const image = useMySurveyImage(bookingId, survey.survey.id, survey.survey.hasImage)
  const imageUrl = useObjectUrl(image.data)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => surveyAnswersSchema(survey.survey.questions), [survey.survey.questions])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SurveyFormValues>({
    resolver: zodResolver(schema),
    defaultValues: toFormValues(survey),
  })
  //#endregion

  //#region Functions
  const readOnly = isAnswered || hasAnswers(survey)
  const goToList = () => {
    const listState: MySurveysState = { bookingId }
    void navigate('/my-surveys', { state: listState })
  }
  //#endregion

  //#region Handlers
  const onValid = async (values: SurveyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ bookingId, surveyId: survey.survey.id, input: toInput(survey, values) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (invalid: FieldErrors<SurveyFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formMySurvey" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={readOnly}>
        <Alert tone="info" title={pageTitle}>You have already answered this survey. Your answers are shown below and cannot be changed.</Alert>
      </Show>
      <Show when={survey.survey.hasImage}>
        <ImagePreview id="imgMySurveyCover" src={imageUrl} alt={survey.survey.title} caption={survey.survey.title} loading={image.isLoading} aspect="banner" />
      </Show>
      <Show when={!readOnly}>
        <FormRequiredNote id="txtMySurveyRequiredNote" />
      </Show>
      <FormSection id="sectionMySurvey" title={survey.survey.title}>
        {survey.survey.questions.map((question, index) => (
          <SurveyQuestionField key={question.id} control={control} index={index} question={question} readOnly={readOnly} />
        ))}
      </FormSection>
      <FormActions>
        <Show when={!readOnly}>
          <Button startIcon={<Icon as={Save} />} id="btnSubmitMySurvey" type="submit" variant="primary" loading={isSubmitting}>Submit</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelMySurvey" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
