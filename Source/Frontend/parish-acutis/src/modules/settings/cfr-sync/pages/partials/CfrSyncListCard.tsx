import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { RefreshCw } from '@app/components/icons/fontAwesome'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncList } from '../../hooks/useCfrSync'
import type { CfrSyncListItem } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, cfrSyncErrorText, cfrSyncRowActionLabel, cfrSyncRowName, cfrSyncStatusText, cfrSyncStatusTone, toCfrSyncListQuery, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { validateCfrSyncSearch } from '../../validators/CfrSync.validator'

/** The longest error shown in a cell before it is cut (the tooltip holds the whole text). */
const ERROR_PREVIEW_LENGTH = 80

interface CfrSyncListCardProps {
  config: CfrSyncKindConfig
  /** The status the list is filtered on (a key of the Status dropdown); `undefined` or `All` lists every status. The parent keys the card by it, so a new status starts on the first page. */
  status?: string
  /** True for the Read/Write right: every row then has its button. */
  canWrite: boolean
  /** True while a run is in progress: the row buttons are disabled. */
  busy: boolean
  /** True when CFR is configured: the row buttons are disabled until it is. */
  configured: boolean
  onMigrateRow: (row: CfrSyncListItem) => void
}

/**
 * The organizations (the dioceses, or the parishes and their missions) and the status of their latest push, in one table: the search of the table and the status chosen by the page, paged, sorted, searched and
 * filtered on the server (rule F-14). The column ids are the sort keys the API whitelists. Every row has one button: Migrate (enable the organization and send all its users) or, for one already migrated, Sync Again
 * (send only what is not synced yet). The page puts it inside its own card.
 */
export function CfrSyncListCard({ config, status, canWrite, busy, configured, onMigrateRow }: CfrSyncListCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toCfrSyncListQuery(state, status)
  const searchProblem = validateCfrSyncSearch(state.search)
  const { data, isLoading, isFetching, error } = useCfrSyncList(config, query, searchProblem === undefined)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncListItem>[]>(() => [
    { id: 'EntityType', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'DisplayName', header: 'Name', accessorFn: (row) => cfrSyncRowName(row) },
    { id: 'EntityId', header: 'Identifier', accessorKey: 'identifier' },
    { id: 'email', header: 'Contact Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => cfrSyncStatusText(row.status),
      cell: ({ row }) => <Badge tone={cfrSyncStatusTone(row.original.status)} dot>{cfrSyncStatusText(row.original.status)}</Badge>,
    },
    { id: 'LastProcessedDate', header: 'Last Synced', accessorFn: (row) => formatUtcDateTime(row.lastProcessedDate) },
    {
      id: 'error',
      header: 'Last Error',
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
        <Show when={canWrite}>
          <Button id={`btnMigrateCfrRow${row.original.entityType}${row.original.entityId}`} size="xs" variant={row.original.status === 'Synced' ? 'outline' : 'success'} startIcon={<Icon as={RefreshCw} />} disabled={busy || !configured} onClick={() => { onMigrateRow(row.original) }}>
            {cfrSyncRowActionLabel(row.original.status)}
          </Button>
        </Show>
      ),
    },
  ], [canWrite, busy, configured, onMigrateRow])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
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
        exportFileName="cfr-sync"
        emptyTitle="No Records Found"
        emptyDescription="Try a different search or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
