import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Ban } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import { Grid, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard, ProgressBar, Tooltip } from '@app/components/ui'
import { intToText, shortenText } from '@app/utilities/valueConvert'
import type { CfrSyncProgress, CfrSyncRunRow } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, cfrSyncErrorText, cfrSyncProgressLabel, cfrSyncProgressMax, cfrSyncRowName, cfrSyncRowsCutNote, cfrSyncStatusTone, cfrSyncSucceededLabel } from '../../utils/cfrSyncUtils'

/** The longest message shown in a cell before it is cut (the tooltip holds the whole text). */
const MESSAGE_PREVIEW_LENGTH = 80

interface CfrSyncRunPanelProps {
  /** The progress of the current or latest run; `undefined` before the first run (the panel is not shown). */
  progress: CfrSyncProgress | undefined
  isRunning: boolean
  stopRequested: boolean
  /** Stops the run after the batch in flight. */
  onStop: () => void
}

/**
 * The run of the sync: while it goes on, the progress bar, the counts added up over the batches and a Stop button that ends the run after the current batch; when it has ended, the totals
 * and a table of the result rows of the run (type, name, status, outcome, error code and message). A preview shows `Would Send` rows.
 */
export function CfrSyncRunPanel({ progress, isRunning, stopRequested, onStop }: CfrSyncRunPanelProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncRunRow>[]>(() => [
    { id: 'entityType', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'name', header: 'Name', accessorFn: (row) => cfrSyncRowName(row) },
    {
      id: 'status',
      header: 'Status',
      accessorKey: 'status',
      cell: ({ row }) => <Badge tone={cfrSyncStatusTone(row.original.status)} dot>{row.original.status}</Badge>,
    },
    { id: 'outcome', header: 'Outcome', accessorFn: (row) => row.outcome ?? '-' },
    { id: 'errorCode', header: 'Error Code', accessorFn: (row) => row.errorCode ?? '-' },
    {
      id: 'message',
      header: 'Message',
      accessorFn: (row) => row.message ?? '-',
      cell: ({ row }) => <Tooltip content={cfrSyncErrorText(row.original.errorCode, row.original.message)}>{shortenText(row.original.message, MESSAGE_PREVIEW_LENGTH) || '-'}</Tooltip>,
    },
  ], [])
  //#endregion

  //#region Render
  if (!progress) return null
  return (
    <PrimaryCard
      id="sectionCfrSyncRun"
      title={isRunning ? 'Sync In Progress' : 'Sync Result'}
      actions={(
        <>
          <Show when={progress.dryRun}>
            <Badge tone="info">Preview Only</Badge>
          </Show>
          <Show when={isRunning}>
            <Button id="btnStopCfrSync" variant="outline" size="sm" startIcon={<Icon as={Ban} />} disabled={stopRequested} onClick={onStop}>
              {stopRequested ? 'Stopping After Current Batch' : 'Stop After Current Batch'}
            </Button>
          </Show>
        </>
      )}
    >
      <Stack gap={4}>
        <ProgressBar value={progress.processed} max={cfrSyncProgressMax(progress)} label={cfrSyncProgressLabel(progress)} tone={isRunning ? 'primary' : (progress.remaining > 0 ? 'warning' : 'success')} />
        <Grid cols="kpi-5" gap={3}>
          <StatCard id="statCfrSyncProcessed" label="Processed" value={intToText(progress.processed)} muted={progress.processed === 0} />
          <StatCard id="statCfrSyncSucceeded" label={cfrSyncSucceededLabel(progress.dryRun)} value={intToText(progress.succeeded)} muted={progress.succeeded === 0} />
          <StatCard id="statCfrSyncFailed" label="Failed" value={intToText(progress.failed)} muted={progress.failed === 0} tone="danger" />
          <StatCard id="statCfrSyncSkipped" label="Skipped" value={intToText(progress.skipped)} muted={progress.skipped === 0} tone="warning" />
          <StatCard id="statCfrSyncRemaining" label="Remaining" value={intToText(progress.remaining)} muted={progress.remaining === 0} tone="info" />
        </Grid>
        <Show when={progress.rows.length > 0}>
          <DataTable
            id="tblCfrSyncRunRows"
            level="secondary"
            columns={columns}
            data={progress.rows}
            getRowId={(row) => `${row.entityType}-${row.identifier}`}
            searchPlaceholder="Search the result rows..."
            hidePrint
            emptyTitle="No Result Rows"
          />
        </Show>
        <Show when={progress.rowsCut}>
          <Text id="txtCfrSyncRowsCut" size="sm" tone="muted">{cfrSyncRowsCutNote()}</Text>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
