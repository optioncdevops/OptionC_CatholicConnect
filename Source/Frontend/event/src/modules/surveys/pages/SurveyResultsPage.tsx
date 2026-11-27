import { useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { FilterBar, Heading, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useSurveyEdit, useSurveyReport } from '../hooks/useSurveys'
import { responseCountText, toResultEventOptions, toResultsState } from '../utils/surveyUtils'
import { SURVEY_CODES } from '../validators/Survey.validator'
import { QuestionResultCard } from './partials/QuestionResultCard'
import { PendingRespondentsTable } from './partials/PendingRespondentsTable'
import { RespondentsTable } from './partials/RespondentsTable'
import { useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Survey Results'

/**
 * Survey Results (`/survey-results`): per question the answers counted (a bar per option) or listed (text), and the respondents; the survey and
 * the event it starts with travel in the router state (rule F-22). A default survey has a filter by event (every event first); an event survey
 * is always the results of its own event.
 */
export default function SurveyResultsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const resultsState = toResultsState(useRouteIdentity())
  const id = resultsState?.id ?? 0
  const survey = useSurveyEdit(id)
  //#endregion

  //#region States
  const [eventFilter, setEventFilter] = useState<string | null>(resultsState?.eventId === undefined ? null : idToText(resultsState.eventId))
  const report = useSurveyReport(id, toPositiveInt(eventFilter))
  //#endregion

  //#region Render
  if (!resultsState) return <Navigate to="/surveys" replace />
  if (survey.isLoading || report.isLoading) return <PageSpinner />
  if (survey.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(survey.error)}</Alert>
  if (report.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(report.error)}</Alert>
  if (!survey.data || !report.data) return <PageSpinner />

  const result = report.data
  const isDefault = survey.data.survey?.eventId === null
  const isParticipantSurvey = intToText(survey.data.survey?.audience) === SURVEY_CODES.audienceParticipants
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToSurveys" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/surveys') }}>Back To Surveys</Button>}
      />
      <Heading id="txtSurveyResultsTitle" level={3}>{result.title}</Heading>
      <Text id="txtSurveyResponseCount" tone="muted">{responseCountText(result.responseCount)}</Text>
      <Show when={isDefault}>
        <FilterBar>
          <Select
            id="filterSurveyResultsEvent"
            label="Filter By Event"
            placeholder="All events"
            clearable={false}
            searchable={false}
            options={toResultEventOptions(survey.data.events)}
            value={eventFilter ?? SURVEY_CODES.defaultEvent}
            onChange={(value) => { setEventFilter(value === null || value === SURVEY_CODES.defaultEvent ? null : value) }}
          />
        </FilterBar>
      </Show>
      {result.questions.map((question) => (
        <QuestionResultCard key={question.id} pageTitle={PAGE_TITLE} surveyId={id} question={question} responseCount={result.responseCount} eventFilter={eventFilter} />
      ))}
      <PrimaryCard title="Respondents">
        <RespondentsTable pageTitle={PAGE_TITLE} surveyId={id} eventFilter={eventFilter} />
      </PrimaryCard>
      <Show when={isParticipantSurvey}>
        <PrimaryCard title="Not Answered">
          <PendingRespondentsTable pageTitle={PAGE_TITLE} surveyId={id} eventFilter={eventFilter} />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
