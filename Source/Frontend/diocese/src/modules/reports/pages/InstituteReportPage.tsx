import { useState } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs } from '@app/components/ui'
import type { ReportPrinter } from '../hooks/usePrintRows'
import type { InstituteTabKey } from '../types/Report.types'
import { INSTITUTE_TABS, REPORT_TITLES } from '../utils/reportUtils'
import { InstituteMembersTab } from './partials/InstituteMembersTab'
import { InstitutesTab } from './partials/InstitutesTab'
import { InstitutionsTab } from './partials/InstitutionsTab'

/**
 * The Institute Report (legacy institute report): three tabs, Institutes, Members (the pastors of an institute, filterable by institute) and Institutions (the institutions of the
 * diocese's parishes). Each tab is a server-bound table with its own paged endpoint; Export CSV writes the whole filtered list of the tab and Print reads every row of the tab (with its search and filter) and prints them as a report sheet.
 */
export default function InstituteReportPage() {
  //#region States
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  const [tab, setTab] = useState<InstituteTabKey>('institutes')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={REPORT_TITLES.institutes}
        actions={<Button id="btnPrintInstituteReport" variant="outline" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button>}
      />
      <Tabs id="tabsInstituteReport" items={INSTITUTE_TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'institutes'}>
        <InstitutesTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'members'}>
        <InstituteMembersTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'institutions'}>
        <InstitutionsTab onPrintChange={setPrinter} />
      </Show>
    </Stack>
  )
  //#endregion
}
