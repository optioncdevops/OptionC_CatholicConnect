import { useMemo, useState } from 'react'
import { ClipboardList, FileSpreadsheet, Printer } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { Fact, FilterBar, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, SecondaryCard, Skeleton, Tooltip } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useExportSurveyReport, useReportSurveys, useSurveyReportSummary } from '../hooks/useSurveys'
import {
  ALL_VALUE, SURVEY_REPORT_FILE_NAME, reportEventOptions, reportQuestionOptions, questionNumberOf, reportSurveyOptions, toReportFilter,
} from '../utils/surveyUtils'
import { SurveyQuestionReportCard } from './partials/SurveyQuestionReportCard'
import { SurveySummaryTable } from './partials/SurveySummaryTable'

const PAGE_TITLE = 'Survey Report'

/**
 * Survey Report (`/survey-report`, Admin, menu 222; legacy `survey-report`; the SuperAdmin's Default Survey Report was removed with the role,
 * script 070): the API scopes the surveys by the token (the organisation's event surveys and default surveys). Filters Survey Name, Question
 * Name and Event; the summary table (Sno, Question, Answered Count, Option - Answered Count (Percentage)); per question the Options filter and the
 * respondents (Name, Answer), paged on the server; Export To Excel (built on the server) and Print (the browser).
 */
export default function SurveyReportPage() {
  //#region Hooks
  const pageTitle = PAGE_TITLE
  const surveys = useReportSurveys()
  const exportReport = useExportSurveyReport()
  //#endregion

  //#region States
  const [surveyText, setSurveyText] = useState(ALL_VALUE)
  const [questionText, setQuestionText] = useState(ALL_VALUE)
  const [eventText, setEventText] = useState(ALL_VALUE)
  const surveyId = toPositiveInt(surveyText) ?? surveys.data?.[0]?.surveyId
  const baseFilter = useMemo(() => (surveyId === undefined ? undefined : toReportFilter(surveyId, ALL_VALUE)), [surveyId])
  const viewFilter = useMemo(() => (surveyId === undefined ? undefined : toReportFilter(surveyId, eventText, questionText)), [surveyId, eventText, questionText])
  const base = useSurveyReportSummary(baseFilter)
  const view = useSurveyReportSummary(viewFilter)
  const surveyOptions = useMemo(() => reportSurveyOptions(surveys.data ?? []), [surveys.data])
  const questionOptions = useMemo(() => reportQuestionOptions(base.data?.questions ?? []), [base.data])
  const eventOptions = useMemo(() => reportEventOptions(base.data?.events ?? []), [base.data])
  const respondentFilter = useMemo(() => (surveyId === undefined ? undefined : toReportFilter(surveyId, eventText)), [surveyId, eventText])
  const eventName = base.data?.events.find((event) => idToText(event.eventId) === eventText)?.eventName ?? 'All'
  const loadError = surveys.error ?? base.error ?? view.error
  //#endregion

  //#region Handlers
  const handleSurvey = (value: string) => {
    setSurveyText(value)
    setQuestionText(ALL_VALUE)
    setEventText(ALL_VALUE)
  }

  const handleExport = () => {
    if (surveyId === undefined) return
    exportReport.mutate(toReportFilter(surveyId, eventText), {
      onSuccess: (file) => { downloadBlob(file, SURVEY_REPORT_FILE_NAME) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const handlePrint = () => { window.print() }
  //#endregion

  //#region Render
  if (surveys.isLoading) return <PageSpinner />

  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <PagePanel>
      <Show when={loadError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
      </Show>
      <Show when={!surveys.error && surveys.data?.length === 0}>
        <EmptyState icon={<Icon as={ClipboardList} size="lg" />} title="No Survey Found" description="No survey has answers to report yet." />
      </Show>
      <Show when={surveyId !== undefined}>
        <FilterBar
          actions={(
            <>
              <Tooltip text="Export To Excel">
                <Button id="btnExportSurveyReport" variant="outline" aria-label="Export To Excel" startIcon={<Icon as={FileSpreadsheet} />} loading={exportReport.isPending} onClick={handleExport} />
              </Tooltip>
              <Tooltip text="Print">
                <Button id="btnPrintSurveyReport" variant="outline" aria-label="Print" startIcon={<Icon as={Printer} />} onClick={handlePrint} />
              </Tooltip>
            </>
          )}
        >
          <Select
            id="ddlReportSurvey"
            label="Survey Name"
            options={surveyOptions}
            clearable={false}
            value={idToText(surveyId)}
            onChange={(value) => { handleSurvey(value ?? '') }}
          />
          <Select
            id="ddlReportQuestion"
            label="Question Name"
            placeholder="All"
            options={questionOptions}
            value={questionText}
            disabled={base.isLoading}
            onChange={(value) => { setQuestionText(value ?? '') }}
          />
          <Select
            id="ddlReportEvent"
            label="Event"
            placeholder="All"
            options={eventOptions}
            value={eventText}
            disabled={base.isLoading}
            onChange={(value) => { setEventText(value ?? '') }}
          />
        </FilterBar>
      </Show>
      <Show when={view.isLoading}>
        <Skeleton height="lg" />
      </Show>
      {view.data && respondentFilter && (
        <SecondaryCard id="cardSurveyReport" title={view.data.surveyTitle}>
          <Stack gap={4}>
            <Grid cols={3}>
              <Fact id="txtReportSurveyTitle" label="Survey Title" value={view.data.surveyTitle} />
              <Fact id="txtReportEventName" label="Event Name" value={eventName} />
            </Grid>
            <SurveySummaryTable questions={view.data.questions} />
            {view.data.questions.map((question, position) => (
              <SurveyQuestionReportCard
                key={`${idToText(view.data?.surveyId)}-${idToText(question.questionId)}-${eventText}`}
                pageTitle={pageTitle}
                filter={respondentFilter}
                question={question}
                index={questionNumberOf(base.data?.questions ?? [], question, position)}
              />
            ))}
          </Stack>
        </SecondaryCard>
      )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
