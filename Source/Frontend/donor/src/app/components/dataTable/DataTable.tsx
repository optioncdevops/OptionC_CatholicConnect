import { Fragment, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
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
import { useQueryClient } from '@tanstack/react-query'
import { ArrowDown, ArrowUp, ArrowUpDown, Columns3, Download, Eye, Loader2, Maximize2, Minimize2, Printer, Search } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { useClickOutside } from '@app/hooks/useClickOutside'
import { useDebounce } from '@app/hooks/useDebounce'
import { CARD_SURFACE, type CardLevel } from '@app/components/ui/Card'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Button } from '@app/components/ui/Button'
import { IconButton } from '@app/components/ui/IconButton'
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
  /**
   * Content of a full-width row under a row (an expanded row, id `{id}Row{rowId}Detail`); `null` or `undefined` shows none. The owner decides
   * which rows are expanded (for example a toggle button in a column).
   */
  renderSubRow?: (row: T) => ReactNode
}

/** The row-actions column (`actionsColumn`) always leads the table, so the buttons sit at the same place on every list; the other columns keep their order. */
const actionsFirst = <T,>(columns: ColumnDef<T>[]): ColumnDef<T>[] => [...columns.filter((c) => c.id === 'actions'), ...columns.filter((c) => c.id !== 'actions')]

const ALIGN = { left: 'text-left', right: 'text-right', center: 'text-center' }

/**
 * The one data table (TanStack Table): sort, search, paging, column visibility, row selection and CSV export, over a full list
 * (client mode) or one server page (`server` prop). Cells are defined by column definitions; row actions by `actionsColumn`.
 */
/** True when a click landed on a control inside a row (a button, link, menu or checkbox): that click belongs to the control, not to the row. */
const isInteractiveTarget = (target: EventTarget): boolean => target instanceof Element && target.closest('button, a, input, select, textarea, [role="menu"], [role="menuitem"]') !== null

export function DataTable<T>({
  id, columns, data, getRowId, loading, searchable = true, searchPlaceholder = 'Search...', selectable, onSelectionChange, exportFileName, columnMenu = true,
  onRowClick, toolbarActions, bulkActions, emptyTitle = 'Nothing to show', emptyDescription, emptyAction, initialPageSize = appConfig.defaultPageSize, server, exportAll, level = 'primary',
  renderSubRow,
}: DataTableProps<T>) {
  const [sorting, setSorting] = useState<SortingState>([])
  const [pagination, setPagination] = useState<PaginationState>({ pageIndex: 0, pageSize: initialPageSize })
  const [globalFilter, setGlobalFilter] = useState('')
  const [visibility, setVisibility] = useState<VisibilityState>({})
  const [selection, setSelection] = useState<RowSelectionState>({})
  const [exporting, setExporting] = useState(false)
  const [fullscreen, setFullscreen] = useState(false)
  const queryClient = useQueryClient()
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

  // Fullscreen: Escape leaves it.
  useEffect(() => {
    if (!fullscreen) return
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') setFullscreen(false) }
    window.addEventListener('keydown', onKey)
    return () => { window.removeEventListener('keydown', onKey) }
  }, [fullscreen])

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
    <>
    {fullscreen && <div className="fixed inset-0 z-50 bg-slate-900/70 backdrop-blur-[1px]" onClick={() => { setFullscreen(false) }} aria-hidden />}
    <div className={cn('relative min-w-0 overflow-hidden', CARD_SURFACE[level], 'bg-surface dark:bg-surface-raised', fullscreen && 'fixed inset-4 z-[60] flex flex-col')}>
      {loading && <div className="absolute inset-x-0 top-0 z-10 h-1 animate-pulse bg-primary-600" role="progressbar" aria-label="Loading" />}
      {(searchable || columnMenu || exportFileName || toolbarActions) && (
        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-line bg-surface-muted p-2.5">
          <div className="flex flex-wrap items-center gap-2">
            {exportFileName && (
              <div className="flex items-center gap-1">
                <span className="text-xs font-medium text-fg-muted">Export:</span>
                <IconButton id={id ? `${id}Export` : undefined} label="Download CSV" size="sm" tone="primary" icon={exporting ? <Loader2 className="size-4 animate-spin" /> : <Download className="size-4" />} disabled={rows.length === 0 || exporting} onClick={() => { void exportCsv() }} />
                <IconButton id={id ? `${id}Print` : undefined} label="Print" size="sm" tone="primary" icon={<Printer className="size-4" />} disabled={rows.length === 0} onClick={() => { window.print() }} />
              </div>
            )}
            {selectedRows.length > 0 && bulkActions?.(selectedRows)}
            {toolbarActions}
          </div>
          <div className="flex w-full flex-wrap items-center gap-2 sm:w-auto sm:justify-end">
            {columnMenu && <ColumnMenu id={id} columns={table.getAllLeafColumns().filter((c) => c.getCanHide() && !c.columnDef.meta?.system)} />}
            <IconButton id={id ? `${id}Fullscreen` : undefined} label={fullscreen ? 'Exit Fullscreen' : 'Fullscreen'} size="sm" icon={fullscreen ? <Minimize2 className="size-4" /> : <Maximize2 className="size-4" />} onClick={() => { setFullscreen((v) => !v) }} className="border border-line-strong bg-surface" />
            {searchable && (
              <div className="relative w-full sm:w-56">
                <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
                <input
                  id={id ? `${id}Search` : undefined}
                  type="search"
                  aria-label="Search Table"
                  placeholder={searchPlaceholder}
                  value={server ? searchText : globalFilter}
                  onChange={(e) => { if (server) setSearchText(e.target.value); else { setGlobalFilter(e.target.value) } }}
                  className="h-8 w-full rounded-lg border border-line-strong bg-surface pr-3 pl-9 text-sm text-fg placeholder:text-fg-subtle focus:border-primary-500 focus:ring-2 focus:ring-primary-500/25 focus:outline-none"
                />
              </div>
            )}
          </div>
        </div>
      )}

      <div className={cn('overflow-x-auto', fullscreen && 'min-h-0 flex-1 overflow-y-auto')}>
        <table id={id} className="w-full border-collapse text-sm">
          <thead className="sticky top-0 z-[1] bg-primary-100 text-sm text-fg dark:bg-primary-950">
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => {
                  const sorted = header.column.getIsSorted()
                  const canSort = header.column.getCanSort()
                  const align = header.column.columnDef.meta?.align ?? 'left'
                  return (
                    <th key={header.id} scope="col" aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : undefined} className={cn('border-[1.5px] border-t-0 border-line-strong px-3 py-2 font-bold whitespace-nowrap first:border-l-0 last:border-r-0', ALIGN[align])}>
                      {header.isPlaceholder ? null : canSort ? (
                        <button id={id ? `${id}Sort${toPascalCase(header.column.id)}` : undefined} type="button" onClick={header.column.getToggleSortingHandler()} className="flex w-full items-center justify-between gap-1.5 font-bold hover:text-primary-700 dark:hover:text-primary-300">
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
                  <tr key={i}>{Array.from({ length: visibleColumnCount }, (_, c) => <td key={c} className="border-[1.5px] border-line-strong px-3 py-2.5 first:border-l-0 last:border-r-0"><Skeleton className="h-4 w-full max-w-40" /></td>)}</tr>
                ))
              : rows.map((row) => {
                  const subRow = renderSubRow?.(row.original)
                  return (
                    <Fragment key={row.id}>
                      <tr
                        id={id ? `${id}Row${row.id}` : undefined}
                        data-selected={row.getIsSelected() || undefined}
                        onClick={onRowClick ? (event) => { if (!isInteractiveTarget(event.target)) onRowClick(row.original) } : undefined}
                        className={cn('bg-surface transition-colors even:bg-surface-muted/60 hover:bg-primary-500/[0.08] dark:even:bg-surface-muted/30 data-selected:bg-primary-100 dark:hover:bg-primary-400/10 dark:data-selected:bg-primary-950/60', onRowClick && 'cursor-pointer')}
                      >
                        {row.getVisibleCells().map((cell) => (
                          <td key={cell.id} className={cn('border-[1.5px] border-line-strong px-3 py-1.5 text-fg first:border-l-0 last:border-r-0', ALIGN[cell.column.columnDef.meta?.align ?? 'left'])}>{flexRender(cell.column.columnDef.cell, cell.getContext())}</td>
                        ))}
                      </tr>
                      {subRow !== null && subRow !== undefined && (
                        <tr id={id ? `${id}Row${row.id}Detail` : undefined}>
                          <td colSpan={visibleColumnCount} className="border-[1.5px] border-line-strong bg-surface-muted/40 px-3 py-3 first:border-l-0 last:border-r-0">{subRow}</td>
                        </tr>
                      )}
                    </Fragment>
                  )
                })}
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
        onRefresh={() => { void queryClient.invalidateQueries() }}
      />
    </div>
    </>
  )
}

function ColumnMenu<T>({ id, columns }: { id?: string; columns: Column<T, unknown>[] }) {
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  useClickOutside(ref, () => { setOpen(false) }, open)
  const hiddenCount = columns.filter((column) => !column.getIsVisible()).length
  const lastVisible = columns.length - hiddenCount <= 1
  return (
    <div ref={ref} className="relative">
      <Button id={id ? `${id}Columns` : undefined} variant="outline" size="sm" startIcon={<Columns3 className="size-4" />} aria-expanded={open} onClick={() => { setOpen((v) => !v) }} className={cn(hiddenCount > 0 && 'bg-primary-50 dark:bg-primary-900/30')}>Columns</Button>
      {open && (
        <div className="absolute right-0 z-30 mt-2 flex max-h-96 w-60 animate-pop-in flex-col rounded-lg border border-line bg-surface-raised py-2 shadow-pop">
          <div className="flex items-center justify-between px-3 pb-2">
            <span className="text-sm font-semibold text-fg">Columns</span>
            <button id={id ? `${id}ColumnsShowAll` : undefined} type="button" disabled={hiddenCount === 0} onClick={() => { columns.forEach((column) => { column.toggleVisibility(true) }) }} className="inline-flex items-center gap-1.5 rounded-md text-xs text-primary-600 hover:underline disabled:pointer-events-none disabled:opacity-50 dark:text-primary-300">
              <Eye className="size-3.5" aria-hidden />
              Show All
            </button>
          </div>
          <div className="min-h-0 flex-1 space-y-0.5 overflow-auto px-2">
            {columns.map((column) => {
              const visible = column.getIsVisible()
              return (
                <div key={column.id} className="flex items-center justify-between gap-2 rounded-md px-2 py-1.5 text-sm text-fg hover:bg-surface-muted">
                  <span className="truncate">{columnTitle(column)}</span>
                  <button
                    id={id ? `${id}Column${toPascalCase(column.id)}` : undefined}
                    type="button"
                    role="switch"
                    aria-checked={visible}
                    aria-label={`Show ${columnTitle(column)}`}
                    disabled={visible && lastVisible}
                    onClick={() => { column.toggleVisibility(!visible) }}
                    className={cn('relative inline-flex h-4 w-7 shrink-0 items-center rounded-full transition-colors disabled:cursor-not-allowed disabled:opacity-50', visible ? 'bg-primary-500' : 'bg-line-strong')}
                  >
                    <span className={cn('inline-block size-3 rounded-full bg-white shadow transition-transform', visible ? 'translate-x-3.5' : 'translate-x-0.5')} />
                  </button>
                </div>
              )
            })}
          </div>
        </div>
      )}
    </div>
  )
}
