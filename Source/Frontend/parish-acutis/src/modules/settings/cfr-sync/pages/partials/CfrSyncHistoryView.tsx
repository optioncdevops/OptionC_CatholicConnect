import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncHistory } from '../../hooks/useCfrSync'
import type { CfrSyncAuditRow } from '../../types/CfrSync.types'
import {
  CFR_SYNC_ALL_STATUSES,
  CFR_SYNC_ALL_TYPES,
  cfrSyncEntityLabel,
  cfrSyncErrorText,
  cfrSyncHistoryStatusOptions,
  cfrSyncHistoryStatusText,
  cfrSyncHistoryTypeOptions,
  cfrSyncStatusTone,
  historyStatusOf,
  historyTypeOf,
  toCfrSyncHistoryQuery,
  type CfrSyncKindConfig,
} from '../../utils/cfrSyncUtils'
import { validateCfrSyncSearch } from '../../validators/CfrSync.validator'

/** The longest detail shown in a cell before it is cut (the tooltip holds the whole text). */
const DETAILS_PREVIEW_LENGTH = 100

interface CfrSyncHistoryTableProps {
  config: CfrSyncKindConfig
  /** The type and status chosen on the page. The parent keys the table by them, so a new filter starts on the first page. */
  typeChoice: string
  statusChoice: string
}

/** The history table: every push of the page, newest first, paged, sorted, searched and filtered on the server (rule F-14). The column ids are the sort keys the API whitelists. */
function CfrSyncHistoryTable({ config, typeChoice, statusChoice }: CfrSyncHistoryTableProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const query = toCfrSyncHistoryQuery(state, historyTypeOf(config, typeChoice), historyStatusOf(statusChoice))
  const searchProblem = validateCfrSyncSearch(state.search)
  const { data, isLoading, isFetching, error } = useCfrSyncHistory(config, query, searchProblem === undefined)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncAuditRow>[]>(() => [
    { id: 'EntityType', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'EntityId', header: 'Id', accessorFn: (row) => row.identifier },
    { id: 'DisplayName', header: 'Name', accessorFn: (row) => row.displayName?.trim() || row.identifier },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (row) => cfrSyncHistoryStatusText(row),
      cell: ({ row }) => <Badge tone={cfrSyncStatusTone(cfrSyncHistoryStatusText(row.original))} dot>{cfrSyncHistoryStatusText(row.original)}</Badge>,
    },
    { id: 'outcome', header: 'Outcome', accessorFn: (row) => row.outcome ?? '-', enableSorting: false },
    {
      id: 'details',
      header: 'Details',
      accessorFn: (row) => cfrSyncErrorText(row.errorCode, row.errorMessage),
      cell: ({ row }) => {
        const full = cfrSyncErrorText(row.original.errorCode, row.original.errorMessage)
        return full === '-' ? '-' : <Tooltip content={full}>{shortenText(full, DETAILS_PREVIEW_LENGTH)}</Tooltip>
      },
      enableSorting: false,
    },
    { id: 'ProcessedDate', header: 'Processed', accessorFn: (row) => formatUtcDateTime(row.processedDate) },
  ], [])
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
        id="tblCfrSyncHistory"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`cfr-sync-history-${config.kind.toLowerCase()}`}
        emptyTitle="No History Yet"
        emptyDescription="Nothing was sent to CFR yet, or no push matches the search and filters."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

interface CfrSyncHistoryViewProps {
  /** The kind of the page and everything that differs between Diocese and Parish (title, controller, labels). */
  config: CfrSyncKindConfig
}

/**
 * The "Diocese CFR Sync History" (or Parish) task of the CFR Sync card, built like the reference "Sync School With CFR": the read-only history of every push to CFR, organizations and users together, newest first,
 * with the status (Success, Failed or Skipped), the outcome, the details (CFR's error code and the reason) and the time. A Type and a Status select filter it on the server at once (no Filter button), the search of the
 * table looks in the name, the id and the reason, and the table exports what it shows. Nothing is started or retried here: a migration starts from the Enable task. Every role that may open the page can read it.
 */
export function CfrSyncHistoryView({ config }: CfrSyncHistoryViewProps) {
  //#region States
  const [typeChoice, setTypeChoice] = useState<string>(CFR_SYNC_ALL_TYPES)
  const [statusChoice, setStatusChoice] = useState<string>(CFR_SYNC_ALL_STATUSES)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id="filterCfrHistoryType" label="Type" placeholder="All Types" searchable={false} clearable={false} options={cfrSyncHistoryTypeOptions(config)} value={typeChoice} onChange={(value) => { setTypeChoice(value ?? CFR_SYNC_ALL_TYPES) }} />
        <Select id="filterCfrHistoryStatus" label="Status" placeholder="All Statuses" searchable={false} clearable={false} options={cfrSyncHistoryStatusOptions()} value={statusChoice} onChange={(value) => { setStatusChoice(value ?? CFR_SYNC_ALL_STATUSES) }} />
      </FilterBar>
      <CfrSyncHistoryTable key={`${typeChoice}-${statusChoice}`} config={config} typeChoice={typeChoice} statusChoice={statusChoice} />
    </Stack>
  )
  //#endregion
}
