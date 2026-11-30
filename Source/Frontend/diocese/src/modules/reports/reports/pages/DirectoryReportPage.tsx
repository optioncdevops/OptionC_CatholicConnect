import { useState } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs } from '@app/components/ui'
import type { ReportPrinter } from '../hooks/usePrintRows'
import type { DirectoryTabKey } from '../types/Report.types'
import { DIRECTORY_TABS, REPORT_TITLES } from '../utils/reportUtils'
import { DirectoryAssociationsTab } from './partials/DirectoryAssociationsTab'
import { DirectoryCommunitiesTab } from './partials/DirectoryCommunitiesTab'
import { DirectoryMissionParishesTab } from './partials/DirectoryMissionParishesTab'
import { DirectoryParishesTab } from './partials/DirectoryParishesTab'

/**
 * The Directory report (legacy "Parish Details" report, five PDF sets) as four tabs: Parishes, Mission Parishes, Associations and Communities. Each tab is a server-bound table with
 * its own paged endpoint; Export CSV writes the whole filtered list of the tab and Print reads every row of the tab (with its search) and prints them as a report sheet with a repeating header row; the menu, toolbars and paging are left out.
 */
export default function DirectoryReportPage() {
  //#region States
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  const [tab, setTab] = useState<DirectoryTabKey>('parishes')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={REPORT_TITLES.directory}
        actions={<Button id="btnPrintDirectory" variant="outline" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button>}
      />
      <Tabs id="tabsDirectory" items={DIRECTORY_TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'parishes'}>
        <DirectoryParishesTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'missionParishes'}>
        <DirectoryMissionParishesTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'associations'}>
        <DirectoryAssociationsTab onPrintChange={setPrinter} />
      </Show>
      <Show when={tab === 'communities'}>
        <DirectoryCommunitiesTab onPrintChange={setPrinter} />
      </Show>
    </Stack>
  )
  //#endregion
}
