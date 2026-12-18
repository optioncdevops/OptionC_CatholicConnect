import { useState } from 'react'
import { RadioGroup } from '@app/components/formControls'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Building2, Church } from '@app/components/icons/fontAwesome'
import { Icon, Tabs, type TabItem } from '@app/components/ui'
import type { CfrSyncKind } from '../types/CfrSync.types'
import { CFR_SYNC_KINDS } from '../utils/cfrSyncUtils'
import { CfrSyncEnableView } from './partials/CfrSyncEnableView'
import { CfrSyncHistoryView } from './partials/CfrSyncHistoryView'

const PAGE_TITLE = 'CFR Sync'

/** The two buttons of the page, in the order they are shown. */
const KIND_BUTTONS: TabItem<CfrSyncKind>[] = [
  { key: 'Diocese', id: 'btnCfrSyncKindDiocese', label: 'Diocese', icon: <Icon as={Church} /> },
  { key: 'Parish', id: 'btnCfrSyncKindParish', label: 'Parish', icon: <Icon as={Building2} /> },
]

/** The two tasks of a kind: migrate the organizations (with their users), or read the history of every push. */
type CfrSyncTask = 'enable' | 'history'

/**
 * The CFR Sync page (`/cfr-sync`, menu feature 10): the page title band and one page panel (as the other pages) holding two buttons, Diocese and Parish, like the reference pages "Enable CFR To School" and
 * "Sync School With CFR". Two radio options in the panel choose the task, and the task loads below them: "Enable CFR To Diocese" (or Parish) lists the organizations with a Migrate button (the organization and all
 * its users in one run, with live statistics) and Sync Again for one already migrated; "Diocese CFR Sync History" (or Parish) is the read-only history of every push. The task is keyed by the kind, so
 * they never share a table, a filter or a run.
 */
export default function CfrSyncPage() {
  const [kind, setKind] = useState<CfrSyncKind>('Diocese')
  const [task, setTask] = useState<CfrSyncTask>('enable')
  const config = CFR_SYNC_KINDS[kind]
  const enableTitle = `Enable CFR To ${config.organizationLabel}`
  const historyTitle = `${config.organizationLabel} CFR Sync History`
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Tabs id="navCfrSyncKind" items={KIND_BUTTONS} value={kind} onChange={setKind} />
        <RadioGroup name="cfrSyncTask" label="Task" direction="horizontal" options={[{ id: 'enable', value: enableTitle }, { id: 'history', value: historyTitle }]} value={task} onValueChange={(value) => { setTask(value === 'history' ? 'history' : 'enable') }} />
        {task === 'enable' ? <CfrSyncEnableView key={`${kind}-enable`} config={config} /> : <CfrSyncHistoryView key={`${kind}-history`} config={config} />}
      </PagePanel>
    </Stack>
  )
}
