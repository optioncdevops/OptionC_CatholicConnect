import { Navigate, useLocation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useMySurvey } from '../hooks/useParticipantSurveys'
import { toAnswerSurveyState } from '../utils/participantSurveyUtils'
import { SurveyAnswerForm } from './partials/SurveyAnswerForm'

const PAGE_TITLE = 'My Survey'

/**
 * Answer a survey (`/answer-survey`): the booking and the survey travel in the router state (rule F-22), a page opened without them returns to My
 * Events. A survey answered earlier opens read only with the participant's own answers.
 */
export default function SurveyAnswerPage() {
  //#region Hooks
  const location = useLocation()
  const answerState = toAnswerSurveyState(location.state)
  const survey = useMySurvey(answerState?.bookingId ?? 0, answerState?.surveyId ?? 0)
  //#endregion

  //#region Render
  if (!answerState) return <Navigate to="/my-events" replace />
  if (survey.isLoading) return <PageSpinner />
  if (survey.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(survey.error)}</Alert>
  if (!survey.data) return <PageSpinner />
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SurveyAnswerForm key={survey.data.survey.id} bookingId={answerState.bookingId} survey={survey.data} isAnswered={answerState.isAnswered} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
