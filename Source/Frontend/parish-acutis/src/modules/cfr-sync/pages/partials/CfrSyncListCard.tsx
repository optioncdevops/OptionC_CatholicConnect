import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Dropdown, toDropdownOptions } from '@app/components/formControls'
import { History, Play, RefreshCw } from '@app/components/icons/fontAwesome'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, PrimaryCard, Tabs, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncList } from '../../hooks/useCfrSync'
import type { CfrSyncEntityRef, CfrSyncEntityStatus, CfrSyncListItem, CfrSyncStatusKey, CfrSyncTabKey } from '../../types/CfrSync.types'
import { CFR_SYNC_STATUS_OPTIONS, cfrSyncEntityLabel, cfrSyncErrorText, type CfrSyncKindConfig, cfrSyncRowName, cfrSyncStatusTone, cfrSyncTabItems, toCfrSyncListQuery, toCfrSyncStatusKey } from '../../utils/cfrSyncUtils'
import { validateCfrSyncSearch } from '../../validators/CfrSync.validator'

/** The longest error shown in a cell before it is cut (the tooltip holds the whole text). */
const ERROR_PREVIEW_LENGTH = 80

interface CfrSyncListCardProps {
  config: CfrSyncKindConfig
  /** The counts of the overview, for the numbers on the tabs. */
  entities: readonly CfrSyncEntityStatus[] | undefined
  /** True for the Read/Write right: the rows then have the Sync actions; History is for every role. */
  canWrite: boolean
  /** True while a run or a retry is in progress: the row actions are disabled. */
  busy: boolean
  /** True when CFR is configured: the Sync actions of a row are disabled until it is. */
  configured: boolean
  onSyncRow: (row: CfrSyncListItem) => void
  onSyncScope: (row: CfrSyncListItem) => void
  onHistory: (entity: CfrSyncEntityRef, name: string) => void
}

/**
 * The records and the status of their latest push: tabs by type, a status filter and the search of the table, paged, sorted, searched and filtered on the server (rule F-14). The column
 * ids are the sort keys the API whitelists. A row has History for every role and, for Read/Write, Sync (one row) and, on a diocese, parish or mission, Sync This Diocese / Parish / Mission (scope One).
 */
export function CfrSyncListCard({ config, entities, canWrite, busy, configured, onSyncRow, onSyncScope, onHistory }: CfrSyncListCardProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [tab, setTab] = useState<CfrSyncTabKey>('All')
  const [status, setStatus] = useState<CfrSyncStatusKey>('All')
  //#endregion

  //#region Functions
  const query = toCfrSyncListQuery(state, tab, status)
  const searchProblem = validateCfrSyncSearch(state.search)
  const { data, isLoading, isFetching, error } = useCfrSyncList(config, query, searchProblem === undefined)
  //#endregion

  //#region Handlers
  /** A tab filters the table on the server and returns it to the first page; the search text stays. */
  const handleTabChange = (next: CfrSyncTabKey) => {
    setTab(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  /** A status choice filters the table on the server and returns it to the first page. */
  const handleStatusChange = (value: string | undefined) => {
    setStatus(toCfrSyncStatusKey(value))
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
    actionsColumn<CfrSyncListItem>((row) => [
      ...(canWrite
        ? [{ key: 'sync', id: 'menuItemSyncCfrRow', label: 'Sync', icon: <Icon as={RefreshCw} />, disabled: busy || !configured, onSelect: () => { onSyncRow(row) } }]
        : []),
      ...(canWrite && (row.entityType === 'Diocese' || row.entityType === 'Parish' || row.entityType === 'Mission')
        ? [{
            key: 'scope',
            id: `menuItemSyncCfr${row.entityType}`,
            label: `Sync This ${row.entityType}`,
            icon: <Icon as={Play} />,
            disabled: busy,
            onSelect: () => { onSyncScope(row) },
          }]
        : []),
      { key: 'history', id: 'menuItemHistoryCfrRow', label: 'History', icon: <Icon as={History} />, onSelect: () => { onHistory({ entityType: row.entityType, entityId: row.entityId }, cfrSyncRowName(row)) } },
    ], (row) => cfrSyncRowName(row)),
  ], [canWrite, busy, configured, onSyncRow, onSyncScope, onHistory])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionCfrSyncList" title="Records">
      <Stack gap={4}>
        <Tabs id="tabsCfrSyncType" value={tab} onChange={handleTabChange} items={cfrSyncTabItems(config, entities)} wrap />
        <FilterBar>
          <Dropdown name="ddlCfrSyncStatus" label="Status" options={toDropdownOptions(CFR_SYNC_STATUS_OPTIONS)} value={status} onValueChange={handleStatusChange} clearable={false} />
        </FilterBar>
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
          emptyDescription="Try a different search, type or status."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
