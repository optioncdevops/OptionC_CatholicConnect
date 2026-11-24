import { useCallback, useState } from 'react'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCfrSyncRun, useCfrSyncStatus } from '../../hooks/useCfrSync'
import type { CfrSyncEntityRef, CfrSyncEntityType, CfrSyncListItem, CfrSyncPending, CfrSyncRunOptions, CfrSyncRunOutcome, CfrSyncScope } from '../../types/CfrSync.types'
import { cfrSyncRetryCount, cfrSyncRowName, isCfrSyncOrganizationType, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { CFR_SYNC_MESSAGES } from '../../validators/CfrSync.validator'
import { CfrSyncActionBar } from './CfrSyncActionBar'
import { CfrSyncConfirmDialog } from './CfrSyncConfirmDialog'
import { CfrSyncHistoryModal } from './CfrSyncHistoryModal'
import { CfrSyncListCard } from './CfrSyncListCard'
import { CfrSyncRunPanel } from './CfrSyncRunPanel'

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
 * The CFR data sync of one kind (the Diocese page `/cfr-sync-diocese`, menu feature 10, or the Parish page `/cfr-sync-parish`, feature 11): Sync All and Retry Failed, the progress of the run
 * (in batches of 25 rows, with a Stop), and one table of the records with their status pills and a Sync / Retry / Re-sync button on every row. A run always sends the users with their organizations
 * and is always real; there is no limit on how often anything is sent again. A Read Only role (read from the route of this page's menu entry) sees the records and their history, with no Sync. Every
 * push is asked first (the dialog says that the user passwords go to CFR). Every outcome is toasted with the API's own message (rule F-11). The kind is never sent: the controller of the page decides it.
 */
export function CfrSyncView({ config }: CfrSyncViewProps) {
  //#region Hooks
  const access = useFeatureAccess(config.route)
  const status = useCfrSyncStatus(config)
  const run = useCfrSyncRun(config)
  //#endregion

  //#region States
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
  /** Every run asks first (the users go with their passwords). The users always go with their organizations and a run is never a preview. */
  const requestRun = useCallback((scope: CfrSyncScope, entityId?: number, label?: string, entityType?: CfrSyncEntityType) => {
    setPending({ kind: 'run', options: { scope, entityId, includeUsers: true, dryRun: false }, label, entityType })
  }, [])

  /** The button of a row: a diocese, parish or mission is sent with the users under it (a run of that one organization), a user alone. It works for any status. */
  const handleSyncRow = useCallback((row: CfrSyncListItem) => {
    if (isCfrSyncOrganizationType(row.entityType)) requestRun('One', row.entityId, cfrSyncRowName(row), row.entityType)
    else setPending({ kind: 'row', entity: { entityType: row.entityType, entityId: row.entityId }, label: cfrSyncRowName(row) })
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
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Text id="txtCfrSyncInfo" size="sm" tone="muted">{config.infoLine}</Text>
      <Show when={status.data && !status.data.isConfigured}>
        <Alert tone="warning" title={pageTitle}>The CFR identity of this page is not set up, so nothing can be sent yet.</Alert>
      </Show>
      <Show when={access.canWrite}>
        <CfrSyncActionBar config={config} configured={configured} running={run.isRunning} failedCount={cfrSyncRetryCount(status.data?.entities)} onSyncAll={() => { requestRun('All') }} onRetryFailed={() => { requestRun('FailedOnly') }} />
      </Show>
      <CfrSyncRunPanel progress={run.progress} isRunning={run.isRunning} stopRequested={run.stopRequested} onStop={run.stop} />
      <CfrSyncListCard config={config} entities={status.data?.entities} canWrite={access.canWrite} busy={run.isRunning} configured={configured} onSyncRow={handleSyncRow} onHistory={handleHistory} />
      <CfrSyncConfirmDialog config={config} pending={pending} loading={run.isRunning} onConfirm={handleConfirm} onCancel={() => { setPending(undefined) }} />
      <CfrSyncHistoryModal config={config} entity={history?.entity} name={history?.name ?? ''} onClose={() => { setHistory(undefined) }} />
    </Stack>
  )
  //#endregion
}
