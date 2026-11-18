import { useMemo } from 'react'
import { ArrowLeft, FileText } from 'lucide-react'
import { Navigate, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Heading, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner, ProgressBar } from '@app/components/ui'
import { useEvaluationReport } from '../hooks/useEvaluations'
import type { EvaluationRespondent } from '../types/Evaluation.types'
import { isChoiceQuestion, optionCountLabel, submittedText, toEvaluationState } from '../utils/evaluationUtils'
import { useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Event Evaluation Results'

/**
 * Event Evaluation Results (`/event-evaluation-results`): the staff evaluation of one event counted per question (a bar per option; a text
 * question shows how many answered it) and the staff who answered; the event travels in the router state (rule F-22). When no evaluation form is
 * published the API answers 404 and its message is shown.
 */
export default function EvaluationResultsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const evaluationState = toEvaluationState(useRouteIdentity())
  const report = useEvaluationReport(evaluationState?.eventId ?? 0)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EvaluationRespondent>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name', enableSorting: false },
    { id: 'submittedAt', header: 'First Submitted', accessorFn: (row) => submittedText(row.submittedAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  if (!evaluationState) return <Navigate to="/event-evaluations" replace />
  if (report.isLoading) return <PageSpinner />
  if (report.error) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnBackToEventEvaluations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/event-evaluations') }}>Back To Event Evaluations</Button>} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(report.error)}</Alert>
      </Stack>
    )
  }
  if (!report.data) return <PageSpinner />

  const result = report.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToEventEvaluations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/event-evaluations') }}>Back To Event Evaluations</Button>}
      />
      <Heading id="txtEvaluationResultsTitle" level={3}>{result.title}</Heading>
      <Text id="txtEvaluationResponseCount" tone="muted">{`${String(result.responseCount)} Evaluations`}</Text>
      {result.questions.map((question) => (
        <PrimaryCard key={question.id} title={question.text} description={`${String(question.answerCount)} Of ${String(result.responseCount)} Evaluations Answered This Question`}>
          <Show
            when={isChoiceQuestion(question.questionType)}
            fallback={(
              <Row gap={3} wrap>
                <Text tone="muted">The written answers are in the survey results of the evaluation form.</Text>
                <Button id={`btnEvaluationAnswers${String(question.id)}`} size="sm" variant="outline" startIcon={<Icon as={FileText} />} onClick={() => { void navigate('/survey-results', { state: { id: result.surveyId, eventId: result.eventId ?? evaluationState.eventId } }) }}>View Written Answers</Button>
              </Row>
            )}
          >
            <Stack gap={3}>
              {question.options.map((option) => (
                <ProgressBar key={option.id} label={optionCountLabel(option)} value={option.count} max={Math.max(result.responseCount, 1)} showValue />
              ))}
            </Stack>
          </Show>
        </PrimaryCard>
      ))}
      <PrimaryCard title="Staff Who Evaluated">
        <DataTable
          id="tblEvaluationRespondents"
          columns={columns}
          data={result.respondents}
          getRowId={(row) => `${row.name}-${row.submittedAt}`}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Evaluations Yet"
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
