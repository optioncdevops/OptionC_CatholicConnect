import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { RefreshCw } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncList } from '../../hooks/useCfrSync'
import type { CfrSyncListItem } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, cfrSyncErrorText, cfrSyncRowActionLabel, cfrSyncRowName, cfrSyncStatusText, cfrSyncStatusTone, toCfrSyncListQuery, type CfrSyncGroup, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'
import { validateCfrSyncSearch } from '../../validators/CfrSync.validator'

/** The longest error shown in a cell before it is cut (the tooltip holds the whole text). */
const ERROR_PREVIEW_LENGTH = 80

interface CfrSyncListCardProps {
  config: CfrSyncKindConfig
  /** `organizations` is the Enable page (dioceses, parishes, missions); `users` is the Sync Users page (the users of `organizationId`). */
  group: CfrSyncGroup
  /** The organization whose users are listed (the Sync Users page); the users list is not read while it is `undefined`. */
  organizationId?: number
  /** The status the list is filtered on (a key of the Status dropdown); `undefined` or `All` lists every status. The parent keys the card by it, so a new status starts on the first page. */
  status?: string
  /** True for the Read/Write right: every row then has its button; History is for every role. */
  canWrite: boolean
  /** True while a run or a retry is in progress: the row buttons are disabled. */
  busy: boolean
  /** True when CFR is configured: the row buttons are disabled until it is. */
  configured: boolean
  onSyncRow: (row: CfrSyncListItem) => void
}

/**
 * The records and the status of their latest push, in one table: the search of the table and the status chosen by the page, paged, sorted, searched and filtered on the server (rule F-14). The column ids are the sort
 * keys the API whitelists. The Enable page lists the organizations (Enable / Retry / Re-enable on every row); the Sync Users page lists the users of the chosen organization, with their e-mail (Sync / Retry / Re-sync
 * on every row). Any row can be sent again at any time. The page puts it inside its own card.
 */
export function CfrSyncListCard({ config, group, organizationId, status, canWrite, busy, configured, onSyncRow }: CfrSyncListCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const isUsers = group === 'users'
  const query = toCfrSyncListQuery(state, status, isUsers ? { usersOnly: true, organizationId } : { organizationsOnly: true })
  const searchProblem = validateCfrSyncSearch(state.search)
  const { data, isLoading, isFetching, error } = useCfrSyncList(config, query, searchProblem === undefined && (!isUsers || organizationId !== undefined))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncListItem>[]>(() => [
    ...(isUsers ? [] : [{ id: 'EntityType', header: 'Type', accessorFn: (row: CfrSyncListItem) => cfrSyncEntityLabel(row.entityType) }]),
    { id: 'DisplayName', header: 'Name', accessorFn: (row) => cfrSyncRowName(row) },
    ...(isUsers ? [{ id: 'email', header: 'Email', accessorFn: (row: CfrSyncListItem) => row.email ?? '-', enableSorting: false }] : []),
    { id: 'EntityId', header: 'Identifier', accessorKey: 'identifier' },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => cfrSyncStatusText(row.status, group),
      cell: ({ row }) => <Badge tone={cfrSyncStatusTone(row.original.status)} dot>{cfrSyncStatusText(row.original.status, group)}</Badge>,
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
      header: 'Actions',
      enableSorting: false,
      cell: ({ row }) => (
        <Row gap={2}>
          <Show when={canWrite}>
            <Button id={`btnSyncCfrRow${row.original.entityType}${row.original.entityId}`} size="xs" variant="outline" startIcon={<Icon as={RefreshCw} />} disabled={busy || !configured} onClick={() => { onSyncRow(row.original) }}>
              {cfrSyncRowActionLabel(row.original.status, row.original.entityType)}
            </Button>
          </Show>
        </Row>
      ),
    },
  ], [group, isUsers, canWrite, busy, configured, onSyncRow])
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
