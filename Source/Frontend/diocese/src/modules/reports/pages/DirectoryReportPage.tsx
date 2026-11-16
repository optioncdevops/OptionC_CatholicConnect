import { useState } from 'react'
import { Printer } from 'lucide-react'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, Tabs } from '@app/components/ui'
import type { DirectoryTabKey } from '../types/Report.types'
import { DIRECTORY_TABS, REPORT_TITLES } from '../utils/reportUtils'
import { DirectoryAssociationsTab } from './partials/DirectoryAssociationsTab'
import { DirectoryCommunitiesTab } from './partials/DirectoryCommunitiesTab'
import { DirectoryMissionParishesTab } from './partials/DirectoryMissionParishesTab'
import { DirectoryParishesTab } from './partials/DirectoryParishesTab'

/**
 * The Directory report (legacy "Parish Details" report, five PDF sets) as four tabs: Parishes, Mission Parishes, Associations and Communities. Each tab is a server-bound table with
 * its own paged endpoint; Export CSV writes the whole filtered list of the tab and Print opens the browser's print view of the page (the menu, header and footer are left out).
 */
export default function DirectoryReportPage() {
  //#region States
  const [tab, setTab] = useState<DirectoryTabKey>('parishes')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={REPORT_TITLES.directory}
        actions={<Button id="btnPrintDirectory" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>}
      />
      <Tabs id="tabsDirectory" items={DIRECTORY_TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'parishes'}>
        <DirectoryParishesTab />
      </Show>
      <Show when={tab === 'missionParishes'}>
        <DirectoryMissionParishesTab />
      </Show>
      <Show when={tab === 'associations'}>
        <DirectoryAssociationsTab />
      </Show>
      <Show when={tab === 'communities'}>
        <DirectoryCommunitiesTab />
      </Show>
    </Stack>
  )
  //#endregion
}
