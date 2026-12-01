import { useState } from 'react'
import { RadioGroup } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { ButtonNavbar, PrimaryCard, type ButtonNavbarItem } from '@app/components/ui'
import { usePageTitle } from '@app/hooks/usePageTitle'
import type { CfrSyncKind } from '../types/CfrSync.types'
import { CFR_SYNC_KINDS } from '../utils/cfrSyncUtils'
import { CfrSyncEnableView } from './partials/CfrSyncEnableView'
import { CfrSyncUsersView } from './partials/CfrSyncUsersView'

/** The two buttons of the page, in the order they are shown. */
const KIND_BUTTONS: ButtonNavbarItem<CfrSyncKind>[] = [
  { key: 'Diocese', id: 'btnCfrSyncKindDiocese', label: 'Diocese' },
  { key: 'Parish', id: 'btnCfrSyncKindParish', label: 'Parish' },
]

/** The two tasks of a kind: enable the organizations, or sync the users of an enabled organization. */
type CfrSyncTask = 'enable' | 'users'

/**
 * The CFR Sync page (`/cfr-sync`, menu feature 10): two buttons, Diocese and Parish, and one card for the chosen one, like the reference pages "Enable CFR To School" and "Sync School With CFR". Two radio options in the
 * card choose the task, and the task loads below them: "Enable CFR To Diocese" (or Parish) shows whether each organization is enabled in CFR and enables it; "Sync Diocese With CFR" (or Parish) picks an enabled
 * organization with the Filter button and migrates its users. Users can be synced only after their organization is enabled. Everything can be repeated any number of times. The task is keyed by the kind, so
 * they never share a table, a filter or a run. There is no separate title card: the card carries the name of the task.
 */
export default function CfrSyncPage() {
  usePageTitle('CFR Sync')
  const [kind, setKind] = useState<CfrSyncKind>('Diocese')
  const [task, setTask] = useState<CfrSyncTask>('enable')
  const config = CFR_SYNC_KINDS[kind]
  const enableTitle = `Enable CFR To ${config.organizationLabel}`
  const usersTitle = `Sync ${config.organizationLabel} With CFR`
  return (
    <Stack gap={5}>
      <ButtonNavbar id="navCfrSyncKind" ariaLabel="Choose Organization Type" items={KIND_BUTTONS} value={kind} onChange={setKind} />
      <PrimaryCard id="sectionCfrSync" title={task === 'enable' ? enableTitle : usersTitle}>
        <Stack gap={5}>
          <RadioGroup name="cfrSyncTask" label="Task" direction="horizontal" options={[{ id: 'enable', value: enableTitle }, { id: 'users', value: usersTitle }]} value={task} onValueChange={(value) => { setTask(value === 'users' ? 'users' : 'enable') }} />
          {task === 'enable' ? <CfrSyncEnableView key={`${kind}-enable`} config={config} /> : <CfrSyncUsersView key={`${kind}-users`} config={config} />}
        </Stack>
      </PrimaryCard>
    </Stack>
  )
}
