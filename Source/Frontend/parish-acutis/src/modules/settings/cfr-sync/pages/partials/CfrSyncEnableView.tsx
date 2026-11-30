import { useCallback, useState } from 'react'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCfrSyncRun, useCfrSyncStatus } from '../../hooks/useCfrSync'
import type { CfrSyncListItem, CfrSyncPending, CfrSyncRunOptions, CfrSyncRunOutcome } from '../../types/CfrSync.types'
import { CFR_SYNC_ALL_STATUSES, cfrSyncRowName, cfrSyncStatusOptions, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES } from '../../validators/CfrSync.validator'
import { CfrSyncConfirmDialog } from './CfrSyncConfirmDialog'
import { CfrSyncListCard } from './CfrSyncListCard'
import { CfrSyncRunPanel } from './CfrSyncRunPanel'

interface CfrSyncEnableViewProps {
  /** The kind of the page and everything that differs between Diocese and Parish (title, controller, labels). */
  config: CfrSyncKindConfig
}

/**
 * The "Enable CFR To Diocese" (or Parish) task of the CFR Sync card, built like the reference "Enable CFR To School": a Status select and the table of the organizations (the dioceses, or the parishes and their
 * missions) with their status (Enabled or Not Enabled) and one Enable button on every row. Enabling an organization sends it to CFR alone, without any user; its users are synced in the other task, and only after it is
 * enabled. The button can be used again at any time. A Read Only role (read from the route of this page's menu entry) sees the status with no button. Every push is asked first and every outcome is toasted with the
 * API's own message (rule F-11). The kind is never sent: the controller of the page decides it.
 */
export function CfrSyncEnableView({ config }: CfrSyncEnableViewProps) {
  //#region Hooks
  const access = useFeatureAccess(config.route)
  const status = useCfrSyncStatus(config)
  const run = useCfrSyncRun(config)
  //#endregion

  //#region States
  const [pending, setPending] = useState<CfrSyncPending>()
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

  const startRun = useCallback((options: CfrSyncRunOptions) => { void start(options).then(reportOutcome) }, [start, reportOutcome])
  //#endregion

  //#region Handlers
  /** The button of a row: the diocese, parish (with its missions) or mission is enabled alone, after the question. It works for any status. */
  const handleEnableRow = useCallback((row: CfrSyncListItem) => {
    setPending({ kind: 'run', options: { scope: 'One', entityId: row.entityId, includeUsers: false, dryRun: false }, label: cfrSyncRowName(row), entityType: row.entityType })
  }, [])

  const handleConfirm = () => {
    if (!pending) return
    setPending(undefined)
    if (pending.kind === 'run') startRun(pending.options)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={status.data && !status.data.isConfigured}>
        <Alert tone="warning" title={pageTitle}>The CFR identity of this page is not set up, so nothing can be sent yet.</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCfrEnableStatus" label="Status" placeholder="All Statuses" searchable={false} clearable={false} options={cfrSyncStatusOptions('organizations')} value={statusChoice} onChange={(value) => { setStatusChoice(value ?? CFR_SYNC_ALL_STATUSES) }} />
      </FilterBar>
      <CfrSyncRunPanel progress={run.progress} isRunning={run.isRunning} stopRequested={run.stopRequested} onStop={run.stop} />
      <CfrSyncListCard key={statusChoice} config={config} group="organizations" status={statusChoice} canWrite={access.canWrite} busy={run.isRunning} configured={configured} onSyncRow={handleEnableRow} />
      <CfrSyncConfirmDialog config={config} pending={pending} loading={run.isRunning} onConfirm={handleConfirm} onCancel={() => { setPending(undefined) }} />
    </Stack>
  )
  //#endregion
}
