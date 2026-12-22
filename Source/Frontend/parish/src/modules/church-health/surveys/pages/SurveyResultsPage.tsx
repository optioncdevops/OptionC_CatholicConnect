import { FigureBand } from '@app/components/portal'
import { X, Users, ClipboardList, CircleCheck } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useSurveyResults } from '../hooks/useSurveys'
import { isTextFieldType, resultQuestionDescription, resultQuestionTitle, surveyIdFromState, toOptionBars } from '../utils/surveyUtils'
import { SurveyTextAnswersCard } from './partials/SurveyTextAnswersCard'

const PAGE_TITLE = 'Survey Results'

/**
 * Survey Results (`/survey-results`, the survey id in `location.state`; new, Inventory E): the number of responses, a bar chart of each choice question (the
 * times each option was chosen, a removed option kept) and the text answers of each text question, paged; never the name of the person who answered (P71).
 */
export default function SurveyResultsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = surveyIdFromState(location.state)
  const results = useSurveyResults(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/surveys" replace />
  if (results.isLoading) return <PageSpinner />
  if (results.error || !results.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(results.error)}</Alert>

  const data = results.data
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={data.name}
        actions={<Button startIcon={<Icon as={X} />} id="btnBackToSurveys" variant="outline" onClick={() => { void navigate('/surveys') }}>Back</Button>}
      />
      <FigureBand
        id="secSurveyResultsPageFigures"
        items={[
          { id: 'crdSurveyResultsResponses', label: 'Responses', value: intToText(data.responseCount), icon: <Icon as={Users} /> },
          { id: 'crdSurveyResultsQuestions', label: 'Questions', value: intToText(data.questions.length), icon: <Icon as={ClipboardList} />, tone: 'info' },
          { id: 'crdSurveyResultsStatus', label: 'Status', value: data.isActive ? 'Active' : 'Inactive', icon: <Icon as={CircleCheck} />, tone: data.isActive ? 'primary' : 'warning' },
        ]}
      />
      {data.questions.map((question, index) => (
        <Stack key={question.id} gap={4}>
          <Show when={isTextFieldType(question.fieldType)}>
            <SurveyTextAnswersCard questionId={question.id} title={resultQuestionTitle(question, index)} description={resultQuestionDescription(question, data.responseCount)} pageTitle={PAGE_TITLE} />
          </Show>
          <Show when={!isTextFieldType(question.fieldType)}>
            <BarChartCard title={resultQuestionTitle(question, index)} description={resultQuestionDescription(question, data.responseCount)} data={toOptionBars(question)} />
          </Show>
        </Stack>
      ))}
    </Stack>
  )
  //#endregion
}
