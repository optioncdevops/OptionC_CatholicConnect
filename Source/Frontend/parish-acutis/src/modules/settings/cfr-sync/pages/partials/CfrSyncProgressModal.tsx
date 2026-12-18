import { AlertCircle, Ban, Users } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import type { ColumnDef } from '@tanstack/react-table'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { StatCard } from '@app/components/layout/StatCard'
import { Badge, Button, Icon, Modal, ProgressBar, ProgressSteps, SecondaryCard, Tooltip } from '@app/components/ui'
import { intToText, shortenText } from '@app/utilities/valueConvert'
import { useMemo } from 'react'
import type { CfrSyncProgress, CfrSyncRunRow, CfrSyncRunState } from '../../types/CfrSync.types'
import { buildCfrSyncModalHead, buildCfrSyncStepItems, cfrSyncEntityLabel, cfrSyncErrorText, cfrSyncStatusTone, isCfrSyncOrganizationType, summarizeCfrSyncRun } from '../../utils/cfrSyncUtils'

/** The longest reason shown in a cell before it is cut (the tooltip holds the whole text). */
const REASON_PREVIEW_LENGTH = 100

interface CfrSyncProgressModalProps {
  /** The progress of the current or latest run. */
  progress: CfrSyncProgress
  /** The name of the organization the run is for. */
  label: string | undefined
  isRunning: boolean
  stopRequested: boolean
  /** How the latest run ended; `undefined` while it goes on. */
  finished: CfrSyncRunState | undefined
  /** Stops the run after the batch in flight. */
  onStop: () => void
  /** Closes the modal (only possible once the run is over). */
  onClose: () => void
}

/**
 * The live view of a Migrate or Sync Again run, a modal like the reference "Live Sync" window: the organization is registered first, then its administrators, each on its own line with its count, state and
 * progress bar and the name of the row being sent now. It shows the phase, the status and the overall percent on top, and when the run is over the user count, the issues with their reasons and the rows an
 * earlier run had already synced. The modal can be closed only after the run has ended; a Stop ends the run after the batch in flight (the rows are sent in batches from the browser).
 */
export function CfrSyncProgressModal({ progress, label, isRunning, stopRequested, finished, onStop, onClose }: CfrSyncProgressModalProps) {
  //#region Functions
  const head = useMemo(() => buildCfrSyncModalHead(progress, isRunning, finished), [progress, isRunning, finished])
  const steps = useMemo(() => buildCfrSyncStepItems(progress, isRunning), [progress, isRunning])
  const summary = useMemo(() => summarizeCfrSyncRun(progress), [progress])
  const userCount = useMemo(() => progress.rows.filter((row) => !isCfrSyncOrganizationType(row.entityType)).length, [progress])
  const handleClose = () => {
    if (!isRunning) onClose()
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncRunRow>[]>(() => [
    { id: 'type', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'name', header: 'Name', accessorFn: (row) => row.displayName?.trim() || row.identifier },
    { id: 'status', header: 'Status', accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={cfrSyncStatusTone(row.original.status)} dot>{row.original.status}</Badge> },
    {
      id: 'reason',
      header: 'Reason',
      accessorFn: (row) => cfrSyncErrorText(row.errorCode, row.message),
      cell: ({ row }) => {
        const full = cfrSyncErrorText(row.original.errorCode, row.original.message)
        return full === '-' ? '-' : <Tooltip content={full}>{shortenText(full, REASON_PREVIEW_LENGTH)}</Tooltip>
      },
    },
  ], [])
  //#endregion

  //#region Render
  const problems = summary.failed + summary.skipped
  return (
    <Modal
      id="dlgCfrSyncProgress"
      open
      onClose={handleClose}
      title={`Live Sync - ${label ?? 'CFR'}`}
      size="lg"
      footer={(
        <Row gap={3} wrap>
          <Text id="txtCfrSyncKeepOpen" size="sm" tone="muted">{isRunning ? 'Please keep this window open until the sync finishes.' : 'You can close this window.'}</Text>
          <Show when={isRunning}>
            <Button id="btnStopCfrSync" variant="outline" size="sm" startIcon={<Icon as={Ban} />} disabled={stopRequested} onClick={onStop}>
              {stopRequested ? 'Stopping After Current Batch' : 'Stop After Current Batch'}
            </Button>
          </Show>
          <Button id="btnCloseCfrSyncProgress" variant="outline" size="sm" disabled={isRunning} onClick={handleClose}>Close</Button>
        </Row>
      )}
    >
      <Stack gap={4}>
        <SecondaryCard id="cardCfrSyncHead">
        <Stack gap={2}>
          <Row gap={3} wrap justify="between">
            <Text id="txtCfrSyncPhase" weight="semibold">{head.phase}</Text>
            <Row gap={2}>
              <Badge tone={head.statusTone} dot>{head.statusText}</Badge>
              <Text id="txtCfrSyncPercent" weight="bold">{`${intToText(head.percent)}%`}</Text>
            </Row>
          </Row>
          <ProgressBar value={head.percent} max={100} tone={head.statusTone === 'danger' ? 'danger' : head.statusTone === 'warning' ? 'warning' : head.percent === 100 ? 'success' : 'primary'} />
        </Stack>
        </SecondaryCard>

        <ProgressSteps id="stepsCfrSync" ariaLabel="CFR Sync Steps" steps={steps} />

        <Show when={!isRunning}>
          <Grid cols={2} gap={3}>
            <StatCard label="User Count" value={intToText(userCount)} hint="Eligible For A CFR Login" icon={<Icon as={Users} />} />
            <StatCard label="Issues" value={intToText(problems)} icon={<Icon as={AlertCircle} />} tone="danger" muted={problems === 0} />
          </Grid>
        </Show>

        <Show when={summary.issues.length > 0 && !isRunning}>
          <Stack gap={2}>
            <Text id="txtCfrSyncIssues" size="sm" weight="semibold">{summary.issuesCut ? `Issues (First ${intToText(summary.issues.length)})` : 'Issues'}</Text>
            <DataTable id="tblCfrSyncIssues" level="tertiary" columns={columns} data={summary.issues} getRowId={(row) => `${row.entityType}-${row.identifier}`} exportFileName="cfr-sync-issues" emptyTitle="No Issues" />
          </Stack>
        </Show>
        <Show when={progress.rowsCut}>
          <Text id="txtCfrSyncRowsCut" size="sm" tone="muted">The Figures Count Only The First Rows Of A Very Large Run; The History Page Lists Every Row.</Text>
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
