import { useCallback, useState } from 'react'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCfrSyncRun, useCfrSyncStatus } from '../../hooks/useCfrSync'
import type { CfrSyncEntityRef, CfrSyncEntityType, CfrSyncListItem, CfrSyncPending, CfrSyncRunOptions, CfrSyncRunOutcome, CfrSyncScope } from '../../types/CfrSync.types'
import { cfrSyncRowName, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES } from '../../validators/CfrSync.validator'
import { CfrSyncActionBar } from './CfrSyncActionBar'
import { CfrSyncConfirmDialog } from './CfrSyncConfirmDialog'
import { CfrSyncHistoryModal } from './CfrSyncHistoryModal'
import { CfrSyncListCard } from './CfrSyncListCard'
import { CfrSyncRunPanel } from './CfrSyncRunPanel'
import { CfrSyncStatusCard } from './CfrSyncStatusCard'

/** The record whose history is open. */
interface HistoryTarget {
  entity: CfrSyncEntityRef
  name: string
}

interface CfrSyncViewProps {
  /** The page's kind and everything that differs between the Diocese and the Parish page (title, route, controller, entity types, labels). */
  config: CfrSyncKindConfig
}

/**
 * The CFR data sync of one kind (the Diocese page `/cfr-sync-diocese`, menu feature 10, or the Parish page `/cfr-sync-parish`, feature 11): the overview, the run of the sync in batches of
 * 25 rows with its live progress and a Stop, the result of the run and the records with the status of their latest push. A Read Only role (read from the route of this page's menu
 * entry) sees the overview, the records and their history, with no Sync, Retry or Preview. Every real push is asked first (the dialog says that the user passwords go to CFR); a preview
 * sends nothing and is not asked. Every outcome is toasted with the API's own message (rule F-11). The kind is never sent: the controller of the page decides it.
 */
export function CfrSyncView({ config }: CfrSyncViewProps) {
  //#region Hooks
  const access = useFeatureAccess(config.route)
  const status = useCfrSyncStatus(config)
  const run = useCfrSyncRun(config)
  //#endregion

  //#region States
  const [includeUsers, setIncludeUsers] = useState(true)
  const [dryRun, setDryRun] = useState(false)
  const [pending, setPending] = useState<CfrSyncPending>()
  const [history, setHistory] = useState<HistoryTarget>()
  //#endregion

  //#region Functions
  const configured = status.data?.isConfigured === true
  const { start, retryRow } = run
  const pageTitle = config.title

  /** The toast of the end of a run or a retry: the API's message of the last answer, or the reason the run could not go on. */
  const reportOutcome = useCallback((outcome: CfrSyncRunOutcome) => {
    if (outcome.state === 'failed') notify.failure(pageTitle, outcome.error)
    else if (outcome.state === 'stalled') notify.warning(pageTitle, CFR_SYNC_MESSAGES.runNotAdvancing)
    else if (outcome.last) notify.result(pageTitle, outcome.last)
  }, [pageTitle])

  const startRun = useCallback((options: CfrSyncRunOptions) => { void start(options).then(reportOutcome) }, [start, reportOutcome])
  //#endregion

  //#region Handlers
  /** A real run asks first; a preview sends nothing and starts at once. */
  const requestRun = useCallback((scope: CfrSyncScope, entityId?: number, label?: string, entityType?: CfrSyncEntityType) => {
    const options: CfrSyncRunOptions = { scope, entityId, includeUsers, dryRun }
    if (dryRun) startRun(options)
    else setPending({ kind: 'run', options, label, entityType })
  }, [includeUsers, dryRun, startRun])

  const handleSyncRow = useCallback((row: CfrSyncListItem) => {
    setPending({ kind: 'row', entity: { entityType: row.entityType, entityId: row.entityId }, label: cfrSyncRowName(row) })
  }, [])

  /** From a diocese, parish or mission row: the run of that one organization (and what is under it). */
  const handleSyncScope = useCallback((row: CfrSyncListItem) => {
    requestRun('One', row.entityId, cfrSyncRowName(row), row.entityType)
  }, [requestRun])

  const handleHistory = useCallback((entity: CfrSyncEntityRef, name: string) => { setHistory({ entity, name }) }, [])

  const handleConfirm = () => {
    if (!pending) return
    setPending(undefined)
    if (pending.kind === 'run') startRun(pending.options)
    else void retryRow(pending.entity).then(reportOutcome)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <CfrSyncStatusCard config={config} data={status.data} isLoading={status.isLoading} error={status.error} />
      <Show when={access.canWrite}>
        <CfrSyncActionBar
          config={config}
          configured={configured}
          running={run.isRunning}
          includeUsers={includeUsers}
          dryRun={dryRun}
          onIncludeUsersChange={setIncludeUsers}
          onDryRunChange={setDryRun}
          onSyncAll={() => { requestRun('All') }}
          onRetryFailed={() => { requestRun('FailedOnly') }}
        />
      </Show>
      <CfrSyncRunPanel progress={run.progress} isRunning={run.isRunning} stopRequested={run.stopRequested} onStop={run.stop} />
      <CfrSyncListCard
        config={config}
        entities={status.data?.entities}
        canWrite={access.canWrite}
        busy={run.isRunning}
        configured={configured}
        onSyncRow={handleSyncRow}
        onSyncScope={handleSyncScope}
        onHistory={handleHistory}
      />
      <CfrSyncConfirmDialog config={config} pending={pending} loading={run.isRunning} onConfirm={handleConfirm} onCancel={() => { setPending(undefined) }} />
      <CfrSyncHistoryModal config={config} entity={history?.entity} name={history?.name ?? ''} onClose={() => { setHistory(undefined) }} />
    </Stack>
  )
  //#endregion
}
