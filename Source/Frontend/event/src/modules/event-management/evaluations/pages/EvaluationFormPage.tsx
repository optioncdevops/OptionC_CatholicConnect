import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useEvaluationForm } from '../hooks/useEvaluations'
import { toEvaluationState } from '../utils/evaluationUtils'
import { EvaluationAnswerForm } from './partials/EvaluationAnswerForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Event Evaluation'

/**
 * Evaluate an event (`/evaluate-event`): the evaluation form of the parish with the user's own answers; the event travels in the router state
 * (rule F-22), a page opened without it returns to the list. When no evaluation form is published the API answers 404 and its message is shown.
 */
export default function EvaluationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/event-evaluations')
  const evaluationState = toEvaluationState(useRouteIdentity())
  const eventId = evaluationState?.eventId ?? 0
  const form = useEvaluationForm(eventId)
  //#endregion

  //#region Render
  if (!evaluationState) return <Navigate to="/event-evaluations" replace />
  if (form.isLoading) return <PageSpinner />
  if (form.error) {
    return (
      <Stack gap={4}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnBackToEventEvaluations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/event-evaluations') }}>Back To Event Evaluations</Button>} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
      </Stack>
    )
  }
  if (!form.data) return <PageSpinner />
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtEvaluationEventName" eventId={eventId} name={form.data.eventName} />
      <EvaluationAnswerForm key={form.data.survey.id} eventId={eventId} form={form.data} canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
