import { useState } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs } from '@app/components/ui'
import type { ReportPrinter } from '../hooks/usePrintRows'
import type { CongregationReportTabKey } from '../types/CongregationReport.types'
import { CONGREGATION_REPORT_TABS } from '../utils/congregationReportUtils'
import { REPORT_TITLES } from '../utils/reportUtils'
import { CongregationAssignmentsEndingTab } from './partials/CongregationAssignmentsEndingTab'
import { CongregationAwayTab } from './partials/CongregationAwayTab'
import { CongregationHousesTab } from './partials/CongregationHousesTab'
import { CongregationSummaryTab } from './partials/CongregationSummaryTab'
import { CongregationWorksTab } from './partials/CongregationWorksTab'

/**
 * The Congregation Report (menu "Reports" > "Congregation Report", feature 37, which replaced the Institute Report in RC9): five tabs over the congregations present in the diocese,
 * Summary, Away & Overdue, Assignments Ending, Houses and Works. Each tab is a server-bound table with its own paged endpoint and its own Type filter; Export CSV writes the whole
 * filtered list of the tab and Print reads every row of the tab (with its search and filters) and prints them as a report sheet.
 */
export default function CongregationReportPage() {
  //#region States
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  const [tab, setTab] = useState<CongregationReportTabKey>('summary')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={REPORT_TITLES.congregations}
        actions={<Button id="btnPrintCongregationReport" variant="outline" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button>}
      />
      <Tabs id="tabsCongregationReport" items={CONGREGATION_REPORT_TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'summary'}>
        <CongregationSummaryTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'away'}>
        <CongregationAwayTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'assignmentsEnding'}>
        <CongregationAssignmentsEndingTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'houses'}>
        <CongregationHousesTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'works'}>
        <CongregationWorksTab onPrintChange={setPrinter} />
      </Show>
    </Stack>
  )
  //#endregion
}
