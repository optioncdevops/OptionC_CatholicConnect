import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, TabPanel, Tabs } from '@app/components/ui'
import { useReportLookups } from '../hooks/useReports'
import type { ReportFilters, ReportKey } from '../types/Reports.types'
import { EMPTY_REPORT_FILTERS, REPORTS } from '../utils/reportsUtils'
import { DocumentReportPicker } from './partials/DocumentReportPicker'
import { ReportFilterBar } from './partials/ReportFilterBar'
import { EvaluationsDueReport, OrdinationsReport, StageBySponsorReport } from './partials/TableReports'

const PAGE_TITLE = 'Reports'

/**
 * Reports: the list of reports, then the chosen one with its filters, its table (Export writes Excel) and chart, or the picker of a PDF preview. An Admin
 * reports on the whole seminary; a Formator only on his assigned seminarians.
 */
export default function ReportsPage() {
  //#region Hooks
  const { data: lookups, error } = useReportLookups()
  //#endregion

  //#region States
  const [report, setReport] = useState<ReportKey>('stageBySponsor')
  const [filters, setFilters] = useState<ReportFilters>(EMPTY_REPORT_FILTERS)
  //#endregion

  //#region Functions
  const current = REPORTS.find((item) => item.key === report) ?? REPORTS[0]
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={lookups ? <Badge tone="primary">{lookups.showFormatorFilter ? 'Whole Seminary' : 'My Assigned Seminarians'}</Badge> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Tabs id="tabsReports" value={report} onChange={setReport} wrap items={REPORTS.map((item) => ({ key: item.key, id: `tab${item.key}`, label: item.label }))} />
      <TabPanel tabsId="tabsReports" tabKey={report} tabId={`tab${report}`}>
        <Stack gap={4}>
          <Show when={!current?.document}>
            <Text tone="muted">{current?.description}</Text>
            <ReportFilterBar lookups={lookups} value={filters} onChange={setFilters} />
          </Show>
          <Show when={report === 'stageBySponsor'}><StageBySponsorReport filters={filters} /></Show>
          <Show when={report === 'evaluationsDue'}><EvaluationsDueReport filters={filters} /></Show>
          <Show when={report === 'ordinations'}><OrdinationsReport filters={filters} /></Show>
          <Show when={report === 'releasedEvaluation'}><DocumentReportPicker key="releasedEvaluation" report="releasedEvaluation" title="Released Evaluation" description={current?.description ?? ''} lookups={lookups} /></Show>
          <Show when={report === 'transcript'}><DocumentReportPicker key="transcript" report="transcript" title="Transcript" description={current?.description ?? ''} lookups={lookups} /></Show>
          <Show when={report === 'internshipEvaluation'}><DocumentReportPicker key="internshipEvaluation" report="internshipEvaluation" title="Internship Evaluation" description={current?.description ?? ''} lookups={lookups} /></Show>
        </Stack>
      </TabPanel>
    </Stack>
  )
  //#endregion
}
