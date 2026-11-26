import { useMemo } from 'react'
import { ArrowLeft, ClipboardList } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { idToText } from '@app/utilities/valueConvert'
import { useSurveyReportSummary } from '../hooks/useSurveys'
import { SURVEY_PATHS, SURVEY_ROLES, answersFromState, reportQuestionTitle } from '../utils/surveyUtils'
import { SurveyRespondentsTable } from './partials/SurveyRespondentsTable'

const PAGE_TITLE = 'Survey Answered Details'

/**
 * Survey Answered Details (`/survey-answers`, Admin and SuperAdmin, reached by View on Survey Details; `{ surveyId, eventId? }` in
 * `location.state`; legacy `survey-question-details`). The survey title (and the event of a default survey), then every question with its
 * number, its text ("Removed" when removed after it was answered) and the respondents with their answers, paged on the server. No counts here.
 */
export default function SurveyAnswersPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const target = useMemo(() => answersFromState(routeState), [routeState])
  const filter = useMemo(() => (target ? { surveyId: target.surveyId, eventId: target.eventId } : undefined), [target])
  const { data: summary, isLoading, error } = useSurveyReportSummary(filter)
  const roleId = useSession((state) => state.user?.roleId)
  //#endregion

  //#region Functions
  /** The page the user came from: the SuperAdmin's Default Survey Report, the Admin's Survey Details. */
  const backPath = roleId === SURVEY_ROLES.superAdmin ? SURVEY_PATHS.defaultReport : SURVEY_PATHS.list
  const eventName = summary?.events.find((event) => event.eventId === target?.eventId)?.eventName
  //#endregion

  //#region Handlers
  const handleBack = () => { void navigate(backPath) }
  //#endregion

  //#region Render
  if (!target || !filter) return <Navigate to={backPath} replace />
  if (isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {summary && (
        <PrimaryCard id="cardSurveyAnswers" title={summary.surveyTitle}>
          <Stack gap={4}>
            <Grid cols={3}>
              <Fact id="txtSurveyAnswersTitle" label="Survey Title" value={summary.surveyTitle} />
              <Show when={target.eventId !== undefined}>
                <Fact id="txtSurveyAnswersEvent" label="Event Name" value={eventName ?? '-'} />
              </Show>
            </Grid>
            <Show when={summary.questions.length === 0}>
              <EmptyState icon={<Icon as={ClipboardList} size="lg" />} title="No Questions Found" description="This survey has no questions." />
            </Show>
            {summary.questions.map((question, index) => {
              const key = idToText(question.questionId)
              return (
                <SecondaryCard key={question.questionId} id={`cardSurveyAnswersQuestion${key}`} title={reportQuestionTitle(index)}>
                  <Stack gap={3}>
                    <Row gap={2} wrap>
                      <Text id={`txtSurveyAnswersQuestion${key}`} weight="medium">{question.questionText}</Text>
                      <Show when={question.isRemoved}>
                        <Badge tone="warning">Removed</Badge>
                      </Show>
                    </Row>
                    <SurveyRespondentsTable id={`tblSurveyAnswersQuestion${key}`} pageTitle={PAGE_TITLE} filter={filter} question={question} showEvent />
                  </Stack>
                </SecondaryCard>
              )
            })}
          </Stack>
        </PrimaryCard>
      )}
      <Row gap={2} justify="center">
        <Button id="btnBackSurveyAnswers" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
