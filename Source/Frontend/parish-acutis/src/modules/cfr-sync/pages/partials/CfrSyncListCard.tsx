import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { History, RefreshCw } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncList } from '../../hooks/useCfrSync'
import type { CfrSyncEntityRef, CfrSyncEntityStatus, CfrSyncListItem, CfrSyncStatusKey } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, cfrSyncErrorText, cfrSyncRowActionLabel, type CfrSyncKindConfig, cfrSyncRowName, cfrSyncStatusChips, cfrSyncStatusTone, toCfrSyncListQuery } from '../../utils/cfrSyncUtils'
import { validateCfrSyncSearch } from '../../validators/CfrSync.validator'
import { CfrSyncStatusChips } from './CfrSyncStatusChips'

/** The longest error shown in a cell before it is cut (the tooltip holds the whole text). */
const ERROR_PREVIEW_LENGTH = 80

interface CfrSyncListCardProps {
  config: CfrSyncKindConfig
  /** The counts of the overview, for the numbers on the pills. */
  entities: readonly CfrSyncEntityStatus[] | undefined
  /** True for the Read/Write right: every row then has its Sync button; History is for every role. */
  canWrite: boolean
  /** True while a run or a retry is in progress: the row buttons are disabled. */
  busy: boolean
  /** True when CFR is configured: the Sync buttons are disabled until it is. */
  configured: boolean
  onSyncRow: (row: CfrSyncListItem) => void
  onHistory: (entity: CfrSyncEntityRef, name: string) => void
}

/**
 * The records and the status of their latest push, in one table: the status pills (the only filter, with counts) and the search of the table, paged, sorted, searched and filtered on the server (rule F-14). The
 * column ids are the sort keys the API whitelists. Every row has History and, for Read/Write, one button that sends it again at any time: Sync (never sent), Retry (failed or skipped) or Re-sync (already
 * synced). A diocese, parish or mission is sent with the users under it; a user is sent alone.
 */
export function CfrSyncListCard({ config, entities, canWrite, busy, configured, onSyncRow, onHistory }: CfrSyncListCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<CfrSyncStatusKey>('All')
  //#endregion

  //#region Functions
  const query = toCfrSyncListQuery(state, status)
  const searchProblem = validateCfrSyncSearch(state.search)
  const { data, isLoading, isFetching, error } = useCfrSyncList(config, query, searchProblem === undefined)
  //#endregion

  //#region Handlers
  /** A pill filters the table on the server and returns it to the first page; the search text stays. */
  const handleStatusChange = (next: CfrSyncStatusKey) => {
    setStatus(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncListItem>[]>(() => [
    { id: 'EntityType', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'DisplayName', header: 'Name', accessorFn: (row) => cfrSyncRowName(row) },
    { id: 'EntityId', header: 'Identifier', accessorKey: 'identifier' },
    {
      id: 'Status',
      header: 'Status',
      accessorKey: 'status',
      cell: ({ row }) => <Badge tone={cfrSyncStatusTone(row.original.status)} dot>{row.original.status}</Badge>,
    },
    { id: 'lastOutcome', header: 'Last Outcome', accessorFn: (row) => row.lastOutcome ?? '-', enableSorting: false },
    { id: 'LastProcessedDate', header: 'Last Synced', accessorFn: (row) => formatUtcDateTime(row.lastProcessedDate) },
    {
      id: 'error',
      header: 'Error',
      accessorFn: (row) => cfrSyncErrorText(row.lastErrorCode, row.lastErrorMessage),
      cell: ({ row }) => {
        const full = cfrSyncErrorText(row.original.lastErrorCode, row.original.lastErrorMessage)
        return full === '-' ? '-' : <Tooltip content={full}>{shortenText(full, ERROR_PREVIEW_LENGTH)}</Tooltip>
      },
      enableSorting: false,
    },
    {
      id: 'actions',
      header: 'Action',
      enableSorting: false,
      cell: ({ row }) => (
        <Row gap={2}>
          <Show when={canWrite}>
            <Button id={`btnSyncCfrRow${row.original.entityType}${row.original.entityId}`} size="xs" variant="outline" startIcon={<Icon as={RefreshCw} />} disabled={busy || !configured} onClick={() => { onSyncRow(row.original) }}>
              {cfrSyncRowActionLabel(row.original.status)}
            </Button>
          </Show>
          <Button id={`btnHistoryCfrRow${row.original.entityType}${row.original.entityId}`} size="xs" variant="ghost" startIcon={<Icon as={History} />} onClick={() => { onHistory({ entityType: row.original.entityType, entityId: row.original.entityId }, cfrSyncRowName(row.original)) }}>
            History
          </Button>
        </Row>
      ),
    },
  ], [canWrite, busy, configured, onSyncRow, onHistory])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionCfrSyncList" title="Records">
      <Stack gap={4}>
        <CfrSyncStatusChips chips={cfrSyncStatusChips(entities)} value={status} onChange={handleStatusChange} />
        <Show when={error}>
          <Alert tone="danger" title={config.title}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={searchProblem}>
          <Alert tone="warning" title={config.title}>{searchProblem}</Alert>
        </Show>
        <DataTable
          id="tblCfrSync"
          level="secondary"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => `${row.entityType}-${row.identifier}`}
          loading={isLoading || isFetching}
          searchPlaceholder="Search by name or identifier..."
          exportFileName="cfr-sync"
          emptyTitle="No Records Found"
          emptyDescription="Try a different search or status."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
