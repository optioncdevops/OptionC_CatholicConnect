import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import {
  flexRender,
  getCoreRowModel,
  getFilteredRowModel,
  getPaginationRowModel,
  getSortedRowModel,
  useReactTable,
  type Column,
  type ColumnDef,
  type OnChangeFn,
  type PaginationState,
  type RowSelectionState,
  type SortingState,
  type VisibilityState,
} from '@tanstack/react-table'
import { ArrowDown, ArrowUp, ArrowUpDown, Columns3, Download, Search } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { useClickOutside } from '@app/hooks/useClickOutside'
import { useDebounce } from '@app/hooks/useDebounce'
import { CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Button } from '@app/components/ui/Button'
import { EmptyState } from '@app/components/ui/EmptyState'
import { Skeleton } from '@app/components/ui/Skeleton'
import { DataTablePagination } from './DataTablePagination'
import { columnTitle, downloadCsv, toCsv, toCsvFromItems } from './exportCsv'
import type { ExportAllConfig, ServerSideConfig } from './types'

export interface DataTableProps<T> {
  /**
   * Id of the table (`tblUsers`). The search box is `{id}Search`, the column menu button `{id}Columns`, the CSV button `{id}Export`, the sort
   * buttons `{id}Sort{column}`, a row `{id}Row{rowId}` with its checkbox `{id}Row{rowId}Select`, and the pagination bar `{id}Pagination`.
   */
  id?: string
  columns: ColumnDef<T>[]
  data: T[]
  /** Stable row key (the record id). Without it the row index is used and a selection breaks when the data changes. */
  getRowId?: (row: T) => string
  loading?: boolean
  /** Show the search box. Client mode filters all columns; server mode reports the text. */
  searchable?: boolean
  searchPlaceholder?: string
  selectable?: boolean
  onSelectionChange?: (rows: T[]) => void
  /** Adds the column menu and the CSV button. */
  exportFileName?: string
  columnMenu?: boolean
  onRowClick?: (row: T) => void
  /** Buttons at the right of the toolbar. */
  toolbarActions?: ReactNode
  /** Shown while a row selection exists (bulk actions). */
  bulkActions?: (rows: T[]) => ReactNode
  emptyTitle?: string
  emptyDescription?: string
  emptyAction?: ReactNode
  /** Page size in client mode. */
  initialPageSize?: number
  /** Omit for client-side paging, sorting and search over `data`. */
  server?: ServerSideConfig
  /** Server mode only: the export button then writes EVERY matching row (fetched through `load`), not only the page on screen. */
  exportAll?: ExportAllConfig<T>
  /** The card level the table is drawn as: `primary` on a page (the default), `secondary` inside a primary card or form section, `tertiary` one level deeper. */
  level?: CardLevel
}

const ALIGN = { left: 'text-left', right: 'text-right', center: 'text-center' }

/**
 * The one data table (TanStack Table): sort, search, paging, column visibility, row selection and CSV export, over a full list
 * (client mode) or one server page (`server` prop). Cells are defined by column definitions; row actions by `actionsColumn`.
 */
/** True when a click landed on a control inside a row (a button, link, menu or checkbox): that click belongs to the control, not to the row. */
const isInteractiveTarget = (target: EventTarget): boolean => target instanceof Element && target.closest('button, a, input, select, textarea, [role="menu"], [role="menuitem"]') !== null

/** The columns with the `actions` column (see `actionsColumn`) moved to the front; the order of the others is kept. */
const actionsFirst = <T,>(columns: ColumnDef<T>[]): ColumnDef<T>[] => [...columns.filter((c) => c.id === 'actions'), ...columns.filter((c) => c.id !== 'actions')]

export function DataTable<T>({
  id, columns, data, getRowId, loading, searchable = true, searchPlaceholder = 'Search...', selectable, onSelectionChange, exportFileName, columnMenu = true,
  onRowClick, toolbarActions, bulkActions, emptyTitle = 'Nothing to show', emptyDescription, emptyAction, initialPageSize = appConfig.defaultPageSize, server, exportAll, level = 'primary',
}: DataTableProps<T>) {
  const [sorting, setSorting] = useState<SortingState>([])
  const [pagination, setPagination] = useState<PaginationState>({ pageIndex: 0, pageSize: initialPageSize })
  const [globalFilter, setGlobalFilter] = useState('')
  const [visibility, setVisibility] = useState<VisibilityState>({})
  const [selection, setSelection] = useState<RowSelectionState>({})
  const [exporting, setExporting] = useState(false)
  const [searchText, setSearchText] = useState(server?.state.search ?? '')
  const debouncedSearch = useDebounce(searchText, appConfig.searchDebounceMs)

  const effSorting = server ? server.state.sorting : sorting
  const effPagination: PaginationState = server ? { pageIndex: server.state.pageIndex, pageSize: server.state.pageSize } : pagination

  // Server mode: a new search text goes back to the owner and returns to page one.
  const serverRef = useRef(server)
  useEffect(() => { serverRef.current = server })
  useEffect(() => {
    const s = serverRef.current
    if (s && debouncedSearch !== s.state.search) s.onStateChange({ ...s.state, search: debouncedSearch, pageIndex: 0 })
  }, [debouncedSearch])

  const onSortingChange: OnChangeFn<SortingState> = (updater) => {
    const next = typeof updater === 'function' ? updater(effSorting) : updater
    if (server) server.onStateChange({ ...server.state, sorting: next, pageIndex: 0 })
    else setSorting(next)
  }
  const onPaginationChange: OnChangeFn<PaginationState> = (updater) => {
    const next = typeof updater === 'function' ? updater(effPagination) : updater
    if (server) server.onStateChange({ ...server.state, pageIndex: next.pageIndex, pageSize: next.pageSize })
    else setPagination(next)
  }

  const onRowSelectionChange: OnChangeFn<RowSelectionState> = (updater) => {
    const next = typeof updater === 'function' ? updater(selection) : updater
    setSelection(next)
    onSelectionChange?.(data.filter((row, index) => next[getRowId ? getRowId(row) : String(index)]))
  }

  const allColumns = useMemo<ColumnDef<T>[]>(
    () => selectable
      ? [{
          id: 'select',
          enableSorting: false,
          enableHiding: false,
          meta: { system: true },
          header: ({ table: t }) => (
            <input id={id ? `${id}SelectAll` : undefined} type="checkbox" aria-label="Select All Rows" className="size-4 accent-primary-600" checked={t.getIsAllPageRowsSelected()} ref={(el) => { if (el) el.indeterminate = t.getIsSomePageRowsSelected() }} onChange={t.getToggleAllPageRowsSelectedHandler()} />
          ),
          cell: ({ row }) => <input id={id ? `${id}Row${row.id}Select` : undefined} type="checkbox" aria-label="Select Row" className="size-4 accent-primary-600" checked={row.getIsSelected()} onChange={row.getToggleSelectedHandler()} onClick={(e) => { e.stopPropagation() }} />,
        }, ...actionsFirst(columns)]
      : actionsFirst(columns),
    [columns, selectable, id],
  )

  const table = useReactTable({
    data,
    columns: allColumns,
    meta: { tableId: id },
    getRowId: getRowId ? (row) => getRowId(row) : undefined,
    state: { sorting: effSorting, pagination: effPagination, globalFilter: server ? '' : globalFilter, columnVisibility: visibility, rowSelection: selection },
    onSortingChange,
    onPaginationChange,
    onGlobalFilterChange: setGlobalFilter,
    onColumnVisibilityChange: setVisibility,
    onRowSelectionChange,
    enableRowSelection: Boolean(selectable),
    getCoreRowModel: getCoreRowModel(),
    getSortedRowModel: server ? undefined : getSortedRowModel(),
    getFilteredRowModel: server ? undefined : getFilteredRowModel(),
    getPaginationRowModel: server ? undefined : getPaginationRowModel(),
    manualSorting: Boolean(server),
    manualPagination: Boolean(server),
    manualFiltering: Boolean(server),
    pageCount: server ? Math.max(1, Math.ceil(server.total / effPagination.pageSize)) : undefined,
    autoResetPageIndex: !server,
  })

  const selectedRows = table.getSelectedRowModel().rows.map((r) => r.original)

  const total = server ? server.total : table.getFilteredRowModel().rows.length
  const rows = table.getRowModel().rows
  const visibleColumnCount = table.getVisibleLeafColumns().length

  const exportCsv = async () => {
    if (server && exportAll) {
      setExporting(true)
      try {
        downloadCsv(toCsvFromItems(table.getVisibleLeafColumns(), await exportAll.load()), exportFileName ?? 'export')
      } catch (error) {
        exportAll.onError(error)
      } finally {
        setExporting(false)
      }
      return
    }
    const exportRows = server ? table.getRowModel().rows : table.getSortedRowModel().rows
    downloadCsv(toCsv(table.getVisibleLeafColumns(), exportRows), exportFileName ?? 'export')
  }

  return (
    <div className={cn('min-w-0 overflow-hidden', CARD_SURFACE[level], 'bg-surface dark:bg-surface-raised')}>
      {(searchable || columnMenu || exportFileName || toolbarActions) && (
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-line p-3">
          {searchable ? (
            <div className="relative w-full sm:w-72">
              <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
              <input
                id={id ? `${id}Search` : undefined}
                type="search"
                aria-label="Search Table"
                placeholder={searchPlaceholder}
                value={server ? searchText : globalFilter}
                onChange={(e) => { if (server) setSearchText(e.target.value); else { setGlobalFilter(e.target.value) } }}
                className="h-9 w-full rounded-md border border-line-strong bg-surface pr-3 pl-9 text-sm text-fg placeholder:text-fg-subtle focus:border-primary-500 focus:ring-2 focus:ring-primary-500/25 focus:outline-none"
              />
            </div>
          ) : <span />}
          <div className="flex flex-wrap items-center gap-2">
            {selectedRows.length > 0 && bulkActions?.(selectedRows)}
            {toolbarActions}
            {columnMenu && <ColumnMenu id={id} columns={table.getAllLeafColumns().filter((c) => c.getCanHide() && !c.columnDef.meta?.system)} />}
            {exportFileName && <Button id={id ? `${id}Export` : undefined} variant="outline" size="sm" startIcon={<Download className="size-4" />} loading={exporting} onClick={() => { void exportCsv() }} disabled={rows.length === 0}>Export CSV</Button>}
          </div>
        </div>
      )}

      <div className="overflow-x-auto">
        <table id={id} className="w-full border-collapse text-sm">
          <thead className="bg-surface-muted text-sm text-fg">
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => {
                  const sorted = header.column.getIsSorted()
                  const canSort = header.column.getCanSort()
                  const align = header.column.columnDef.meta?.align ?? 'left'
                  return (
                    <th key={header.id} scope="col" aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : undefined} className={cn('border border-t-0 border-line px-3 py-2 font-bold whitespace-nowrap first:border-l-0 last:border-r-0', ALIGN[align])}>
                      {header.isPlaceholder ? null : canSort ? (
                        <button id={id ? `${id}Sort${toPascalCase(header.column.id)}` : undefined} type="button" onClick={header.column.getToggleSortingHandler()} className="inline-flex items-center gap-1.5 font-bold hover:text-primary-700 dark:hover:text-primary-300">
                          {flexRender(header.column.columnDef.header, header.getContext())}
                          {sorted === 'asc' ? <ArrowUp className="size-3.5" aria-hidden /> : sorted === 'desc' ? <ArrowDown className="size-3.5" aria-hidden /> : <ArrowUpDown className="size-3.5 opacity-40" aria-hidden />}
                        </button>
                      ) : flexRender(header.column.columnDef.header, header.getContext())}
                    </th>
                  )
                })}
              </tr>
            ))}
          </thead>
          <tbody className="[&>tr:last-child>td]:border-b-0">
            {loading
              ? Array.from({ length: Math.min(effPagination.pageSize, 6) }, (_, i) => (
                  <tr key={i}>{Array.from({ length: visibleColumnCount }, (_, c) => <td key={c} className="border border-line px-3 py-2.5 first:border-l-0 last:border-r-0"><Skeleton className="h-4 w-full max-w-40" /></td>)}</tr>
                ))
              : rows.map((row) => (
                  <tr
                    key={row.id}
                    id={id ? `${id}Row${row.id}` : undefined}
                    data-selected={row.getIsSelected() || undefined}
                    onClick={onRowClick ? (event) => { if (!isInteractiveTarget(event.target)) onRowClick(row.original) } : undefined}
                    className={cn('bg-surface transition-colors even:bg-surface-muted/70 hover:bg-primary-50 data-selected:bg-primary-100 dark:hover:bg-primary-950/40 dark:data-selected:bg-primary-950/60', onRowClick && 'cursor-pointer')}
                  >
                    {row.getVisibleCells().map((cell) => (
                      <td key={cell.id} className={cn('border border-line px-3 py-2 text-fg first:border-l-0 last:border-r-0', ALIGN[cell.column.columnDef.meta?.align ?? 'left'])}>{flexRender(cell.column.columnDef.cell, cell.getContext())}</td>
                    ))}
                  </tr>
                ))}
          </tbody>
        </table>
        {!loading && rows.length === 0 && <EmptyState title={emptyTitle} description={emptyDescription} action={emptyAction} />}
      </div>

      <DataTablePagination
        id={id}
        pageIndex={effPagination.pageIndex}
        pageSize={effPagination.pageSize}
        total={total}
        onPageChange={(pageIndex) => { table.setPageIndex(pageIndex) }}
        onPageSizeChange={(pageSize) => { table.setPagination({ pageIndex: 0, pageSize }) }}
      />
    </div>
  )
}

function ColumnMenu<T>({ id, columns }: { id?: string; columns: Column<T, unknown>[] }) {
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  useClickOutside(ref, () => { setOpen(false) }, open)
  return (
    <div ref={ref} className="relative">
      <Button id={id ? `${id}Columns` : undefined} variant="outline" size="sm" startIcon={<Columns3 className="size-4" />} aria-expanded={open} onClick={() => { setOpen((v) => !v) }}>Columns</Button>
      {open && (
        <div className="absolute right-0 z-30 mt-2 w-52 animate-pop-in rounded-lg border border-line bg-surface-raised p-2 shadow-pop">
          {columns.map((column) => (
            <label key={column.id} className="flex cursor-pointer items-center gap-2 rounded-md px-2 py-1.5 text-sm text-fg hover:bg-surface-muted">
              <input id={id ? `${id}Column${toPascalCase(column.id)}` : undefined} type="checkbox" className="size-4 accent-primary-600" checked={column.getIsVisible()} onChange={column.getToggleVisibilityHandler()} />
              {columnTitle(column)}
            </label>
          ))}
        </div>
      )}
    </div>
  )
}
