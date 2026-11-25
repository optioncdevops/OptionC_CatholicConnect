import { useMemo } from 'react'
import { ArrowLeft, ClipboardCheck, Eye } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Heading, PageHeader, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner } from '@app/components/ui'
import { useMySurveys } from '../hooks/useParticipantSurveys'
import type { AnswerSurveyState, MySurveyItem } from '../types/ParticipantSurvey.types'
import { answeredAtText, answeredLabel, toMySurveysState } from '../utils/participantSurveyUtils'

const PAGE_TITLE = 'My Surveys'

/**
 * My Surveys (`/my-surveys`): the Published surveys of the event of one Confirmed booking, with whether the participant answered each (a bounded
 * list of at most 200, so the table runs on the client). A row opens the answer form (Answer) or, once answered, the read-only answers (View);
 * the booking travels in the router state (rule F-22).
 */
export default function MySurveysPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const surveysState = toMySurveysState(location.state)
  const bookingId = surveysState?.bookingId ?? 0
  const surveys = useMySurveys(bookingId)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MySurveyItem>[]>(() => [
    { id: 'title', header: 'Survey', accessorKey: 'title' },
    { id: 'questionCount', header: 'Questions', accessorKey: 'questionCount', meta: { align: 'right' } },
    { id: 'status', header: 'Status', accessorFn: (row) => answeredLabel(row), cell: ({ row }) => <Badge tone={row.original.isAnswered ? 'success' : 'warning'} dot>{answeredLabel(row.original)}</Badge> },
    { id: 'answeredAt', header: 'Answered On', accessorFn: (row) => answeredAtText(row) },
    actionsColumn<MySurveyItem>((row) => {
      const answerState: AnswerSurveyState = { bookingId, surveyId: row.surveyId, isAnswered: row.isAnswered }
      return row.isAnswered
        ? [{ key: 'view', id: 'menuItemViewMySurvey', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/answer-survey', { state: answerState }) } }]
        : [{ key: 'answer', id: 'menuItemAnswerMySurvey', label: 'Answer', icon: <Icon as={ClipboardCheck} />, onSelect: () => { void navigate('/answer-survey', { state: answerState }) } }]
    }),
  ], [bookingId, navigate])
  //#endregion

  //#region Render
  if (!surveysState) return <Navigate to="/my-events" replace />
  if (surveys.isLoading) return <PageSpinner />
  if (surveys.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(surveys.error)}</Alert>
  if (!surveys.data) return <PageSpinner />
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToMyEvents" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/my-events') }}>Back To My Events</Button>}
      />
      <Heading id="txtMySurveysEventName" level={3}>{surveys.data.eventName}</Heading>
      <DataTable
        id="tblMySurveys"
        columns={columns}
        data={surveys.data.items}
        getRowId={(row) => String(row.surveyId)}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Surveys Yet"
        emptyDescription="Surveys of this event appear here once they are published."
      />
    </Stack>
  )
  //#endregion
}
