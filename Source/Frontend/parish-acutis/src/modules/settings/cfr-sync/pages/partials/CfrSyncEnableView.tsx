import { useCallback, useState } from 'react'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCfrSyncRun, useCfrSyncStatus } from '../../hooks/useCfrSync'
import type { CfrSyncListItem, CfrSyncPending, CfrSyncRunOutcome } from '../../types/CfrSync.types'
import { CFR_SYNC_ALL_STATUSES, cfrSyncRowName, cfrSyncStatusOptions, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES } from '../../validators/CfrSync.validator'
import { CfrSyncConfirmDialog } from './CfrSyncConfirmDialog'
import { CfrSyncListCard } from './CfrSyncListCard'
import { CfrSyncProgressModal } from './CfrSyncProgressModal'

interface CfrSyncEnableViewProps {
  /** The kind of the page and everything that differs between Diocese and Parish (title, controller, labels). */
  config: CfrSyncKindConfig
}

/**
 * The "Enable CFR To Diocese" (or Parish) task of the CFR Sync card, built like the reference "Enable CFR To School": a Status select and the table of the organizations (the dioceses, or the parishes and their missions)
 * with their status (Migrated or Not Migrated) and one button on every row. Migrate enables the organization in CFR and sends it together with all of its users in one run; Sync Again on a migrated one checks it and sends only
 * what is not synced yet. A live statistics panel follows the run (no blocking loader) and lists every row that failed with its reason; every push is asked first and ends in a toast with the API's own message (rule F-11).
 * A Read Only role sees the status with no button. The kind is never sent: the controller of the page decides it. The history of every push is the other task of the card.
 */
export function CfrSyncEnableView({ config }: CfrSyncEnableViewProps) {
  //#region Hooks
  const access = useFeatureAccess(config.route)
  const status = useCfrSyncStatus(config)
  const run = useCfrSyncRun(config)
  //#endregion

  //#region States
  const [pending, setPending] = useState<CfrSyncPending>()
  const [runLabel, setRunLabel] = useState<string>()
  const [statusChoice, setStatusChoice] = useState<string>(CFR_SYNC_ALL_STATUSES)
  //#endregion

  //#region Functions
  const configured = status.data?.isConfigured === true
  const { start } = run
  const pageTitle = config.title

  /** The toast of the end of a run: the API's message of the last answer, or the reason the run could not go on. */
  const reportOutcome = useCallback((outcome: CfrSyncRunOutcome) => {
    if (outcome.state === 'failed') notify.failure(pageTitle, outcome.error)
    else if (outcome.state === 'stalled') notify.warning(pageTitle, CFR_SYNC_MESSAGES.runNotAdvancing)
    else if (outcome.last) notify.result(pageTitle, outcome.last)
  }, [pageTitle])
  //#endregion

  //#region Handlers
  /** The button of a row: Migrate sends the organization with all its users; Sync Again (a migrated one) sends only what is not synced yet. Both after the question. */
  const handleMigrateRow = useCallback((row: CfrSyncListItem) => {
    const syncAgain = row.status === 'Synced'
    setPending({ options: { scope: 'One', entityId: row.entityId, includeUsers: true, pendingOnly: syncAgain, dryRun: false }, label: cfrSyncRowName(row), entityType: row.entityType, syncAgain })
  }, [])

  const handleConfirm = () => {
    if (!pending) return
    const { options, label } = pending
    setPending(undefined)
    setRunLabel(label)
    void start(options).then(reportOutcome)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={status.data && !status.data.isConfigured}>
        <Alert tone="warning" title={pageTitle}>The CFR identity of this page is not set up, so nothing can be sent yet.</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCfrEnableStatus" label="Status" placeholder="All Statuses" searchable={false} clearable={false} options={cfrSyncStatusOptions()} value={statusChoice} onChange={(value) => { setStatusChoice(value ?? CFR_SYNC_ALL_STATUSES) }} />
      </FilterBar>
      <CfrSyncListCard key={statusChoice} config={config} status={statusChoice} canWrite={access.canWrite} busy={run.isRunning} configured={configured} onMigrateRow={handleMigrateRow} />
      <Show when={run.progress !== undefined}>
        {run.progress ? <CfrSyncProgressModal progress={run.progress} label={runLabel} isRunning={run.isRunning} stopRequested={run.stopRequested} finished={run.finished} onStop={run.stop} onClose={run.clear} /> : null}
      </Show>
      <CfrSyncConfirmDialog config={config} pending={pending} loading={run.isRunning} onConfirm={handleConfirm} onCancel={() => { setPending(undefined) }} />
    </Stack>
  )
  //#endregion
}
