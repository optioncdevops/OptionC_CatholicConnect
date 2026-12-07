import { useMemo, useState } from 'react'
import { Eye, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, type DateRange } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { loadAllLiturgyReadings, useLiturgyReadingList } from '../../hooks/useLiturgyReadings'
import type { LiturgyReadingQuery, LiturgyReadingSummary } from '../../types/LiturgyReading.types'

const PAGE_TITLE = 'Liturgy Calendar'

/** The newest reading first, as the legacy list showed it; the column ids are the sort keys the API whitelists (`date`, `title`). */
const INITIAL_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'date', desc: true }] }

const NO_RANGE: DateRange = { from: '', to: '' }

interface LiturgyReadingGridProps {
  /** True for the Read/Write right: the row menu then has Edit and Delete. */
  canWrite: boolean
  /** Opens the popup of a reading. */
  onOpen: (id: number) => void
  onEdit: (id: number) => void
  onDelete: (id: number) => void
}

/**
 * The readings as a table, paged, sorted and searched on the server (rule F-14): the title search is a prefix match, the sort is by date or
 * title, and the optional From and To dates narrow the list. The two long texts of a row are cut by the API; the popup shows them whole.
 */
export function LiturgyReadingGrid({ canWrite, onOpen, onEdit, onDelete }: LiturgyReadingGridProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  //#endregion

  //#region Functions
  const query: LiturgyReadingQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    fromDate: range.from || undefined,
    toDate: range.to || undefined,
  }
  const { data, isLoading, isFetching, error } = useLiturgyReadingList(query)
  //#endregion

  //#region Handlers
  /** A new date range goes back to the first page. */
  const handleRangeChange = (value: DateRange) => {
    setRange(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<LiturgyReadingSummary>[]>(() => [
    { id: 'date', header: 'Date', accessorFn: (reading) => formatDate(reading.liturgyDate) },
    { id: 'title', header: 'Title', accessorKey: 'liturgyTitle' },
    { id: 'firstReading', header: 'First Reading', accessorKey: 'firstReading', enableSorting: false },
    { id: 'gospel', header: 'Gospel', accessorKey: 'gospel', enableSorting: false },
    // Edit, Delete, then the other actions (owner order 2026-12-07).
    actionsColumn<LiturgyReadingSummary>((reading) => [
      ...(canWrite
        ? [
            { key: 'edit', id: 'menuItemEditReading', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onEdit(reading.liturgyId) } },
            { key: 'delete', id: 'menuItemDeleteReading', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(reading.liturgyId) } },
          ]
        : []),
      { key: 'view', id: 'menuItemViewReading', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { onOpen(reading.liturgyId) } },
    ]),
  ], [canWrite, onOpen, onEdit, onDelete])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="dtpReadingRange" label="Filter By Date" value={range} onChange={handleRangeChange} />
      </FilterBar>
      <DataTable
        id="tblReadings"
        embedded
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.liturgyId)}
        loading={isLoading || isFetching}
        exportFileName="liturgy-calendar"
        emptyTitle="No Readings Found"
        emptyDescription={canWrite ? 'Try a different search or date range, or add the first reading.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllLiturgyReadings(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
    </Stack>
  )
  //#endregion
}
