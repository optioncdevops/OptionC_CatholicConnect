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
import { AlertTriangle, ArrowDown, ArrowUp, ArrowUpDown, Columns3, Eye, FileSpreadsheet, FileWord, Loader2, Maximize2, Minimize2, Printer, RefreshCw, Search } from '@app/components/icons/fontAwesome'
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
import { columnTitle } from './exportCsv'
import { downloadDocx, downloadXlsx, toExportTable, toExportTableFromItems, type ExportTable } from './exportOffice'
import { printTable } from './exportPrint'
import type { ExportAllConfig, ServerSideConfig } from './types'
import { FilterBarTightContext } from '../layout/filterBarFit'
import { claimFilterSlot, claimTitleSlot } from '../layout/pageHeaderSlot'
import { SEARCH_PLACEHOLDER, searchAllColumns } from './searchAllColumns'
import { Tooltip } from '@app/components/ui/Tooltip'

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
  selectable?: boolean
  onSelectionChange?: (rows: T[]) => void
  /** Adds the column menu and the CSV button. */
  exportFileName?: string
  /** Column ids that start hidden (the person can show them again from the column menu): keeps a wide table inside a laptop screen. */
  initiallyHidden?: readonly string[]
  /** Where the actions column sits: `start` (the default, the first column) or `end` (the last column, for a short list whose name should be read first). */
  actionsPlacement?: 'start' | 'end'
  /** Leave out the toolbar's Print icon: the page prints through its own Print button (all rows, with the report's title and filters). */
  hidePrint?: boolean
  columnMenu?: boolean
  onRowClick?: (row: T) => void
  /** Buttons at the right of the toolbar. */
  toolbarActions?: ReactNode
  /** The table sits inside a card the page already draws (its own frame, shadow and the title and filter slots are left out), so the card is the only frame; the grid, the toolbar and the pager then use the card's full width, with no side padding of their own (2026-12-04). */
  embedded?: boolean
  /** A filter select (or two, with their labels) in a row of their own at the top of the panel, above the toolbar: the list is filtered by a control that belongs to the table, not one floating above its panel. */
  filters?: ReactNode
  /** The last part of the card, under the pager: the Save and Cancel bar of a page whose form is this table (rule F-21: no action bar outside a card). */
  footer?: ReactNode
  /** Shown while a row selection exists (bulk actions). */
  bulkActions?: (rows: T[]) => ReactNode
  emptyTitle?: string
  emptyDescription?: string
  emptyAction?: ReactNode
  /** The message of a failed load (the page passes `errorMessage(error)`, or null when the load worked). While it is set and the table is not loading, an error state ("Could Not Load" with the message) replaces the rows. */
  error?: string | null
  /** Shows a Retry button in the error state; the page refetches. */
  onRetry?: () => void
  /** Page size in client mode. */
  initialPageSize?: number
  /** Omit for client-side paging, sorting and search over `data`. */
  server?: ServerSideConfig
  /** Server mode only: the export button then writes EVERY matching row (fetched through `load`), not only the page on screen. */
  exportAll?: ExportAllConfig<T>
  /** The card level the table is drawn as: `primary` on a page (the default), `secondary` inside a primary card or form section, `tertiary` one level deeper. */
  level?: CardLevel
  /** Inside a dialog: the rows scroll in a box that leaves room for the dialog header, footer and the lines above the table, so the dialog body itself does not scroll as well. Off by default (70% of the screen). */
  fitDialog?: boolean
  /** Optional group header label per row; when consecutive rows change group label, a group subheader row is shown in both desktop table and mobile cards. */
  groupBy?: (row: T) => string
  /** Optional compact mobile card renderer shown below `md` instead of horizontal table scrolling. */
  mobileCard?: (row: T) => ReactNode
}

/** The row-actions column (`actionsColumn`) always leads the table, so the buttons sit at the same place on every list; the other columns keep their order. */
const placeActions = <T,>(columns: ColumnDef<T>[], placement: 'start' | 'end'): ColumnDef<T>[] => {
  const actions = columns.filter((c) => c.id === 'actions')
  const others = columns.filter((c) => c.id !== 'actions')
  return placement === 'end' ? [...others, ...actions] : [...actions, ...others]
}

const ALIGN = { left: 'text-left', right: 'text-right', center: 'text-center' }

/** The least width of a column that holds a control (`meta.minWidth`): sm 8rem, md 10rem, lg 14rem. */
const MIN_WIDTH = { sm: 'min-w-32', md: 'min-w-40', lg: 'min-w-56' }

/** The row-actions column is as wide as its icon buttons (`w-px` with no-wrap content shrinks it to the content), so it does not take a share of the free width. */
const ACTIONS_FIT = 'w-px'

/**
 * The one data table (TanStack Table): sort, search, paging, column visibility, row selection and CSV export, over a full list
 * (client mode) or one server page (`server` prop). Cells are defined by column definitions; row actions by `actionsColumn`.
 */
/** True when a click landed on a control inside a row (a button, link, menu or checkbox): that click belongs to the control, not to the row. */
const isInteractiveTarget = (target: EventTarget): boolean => target instanceof Element && target.closest('button, a, input, select, textarea, label, [role="menu"], [role="menuitem"]') !== null

export function DataTable<T>({
  id, columns, data, getRowId, loading, searchable = true, selectable, onSelectionChange, exportFileName, initiallyHidden, actionsPlacement = 'start', hidePrint, columnMenu = true,
  onRowClick, toolbarActions, embedded = false, filters, footer, bulkActions, emptyTitle = 'Nothing To Show', emptyDescription, emptyAction, error, onRetry, initialPageSize = appConfig.defaultPageSize, server, exportAll, fitDialog = false, level = 'primary', groupBy, mobileCard,
}: DataTableProps<T>) {
  const [sorting, setSorting] = useState<SortingState>([])
  const [pagination, setPagination] = useState<PaginationState>({ pageIndex: 0, pageSize: initialPageSize })
  const [globalFilter, setGlobalFilter] = useState('')
  const [visibility, setVisibility] = useState<VisibilityState>(() => Object.fromEntries((initiallyHidden ?? []).map((columnId) => [columnId, false])))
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
        }, ...placeActions(columns, actionsPlacement)]
      : placeActions(columns, actionsPlacement),
    [columns, selectable, id, actionsPlacement],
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
    globalFilterFn: searchAllColumns,
    getColumnCanGlobalFilter: () => true,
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

  const cardBody = !embedded && level === 'primary' && !fullscreen
  const total = server ? server.total : table.getFilteredRowModel().rows.length
  const rows = table.getRowModel().rows
  const visibleColumnCount = table.getVisibleLeafColumns().length
  const failed = !loading && Boolean(error)
  /** The row actions and selection columns are screen controls: they are left out of a printed table. */
  const printHidden = (columnId: string) => (columnId === 'actions' || columnId === 'select' ? 'print:hidden' : undefined)

  // Fullscreen: Escape leaves it.
  useEffect(() => {
    if (!fullscreen) return
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape') setFullscreen(false) }
    window.addEventListener('keydown', onKey)
    return () => { window.removeEventListener('keydown', onKey) }
  }, [fullscreen])

  /** Writes the table to a file: the whole filtered list in server mode when the page gave `exportAll`, else the rows on screen. */
  const exportAs = async (write: (exported: ExportTable, fileName: string) => void) => {
    const fileName = exportFileName ?? 'export'
    if (server && exportAll) {
      setExporting(true)
      try {
        write(toExportTableFromItems(table.getVisibleLeafColumns(), await exportAll.load()), fileName)
      } catch (error) {
        exportAll.onError(error)
      } finally {
        setExporting(false)
      }
      return
    }
    const exportRows = server ? table.getRowModel().rows : table.getSortedRowModel().rows
    write(toExportTable(table.getVisibleLeafColumns(), exportRows), fileName)
  }

  return (
    <>
    {/* Layers: the full-screen table (backdrop z-40, table z-41) must stay BELOW a Modal (z-50), so a dialog opened from a full-screen table draws on top of it. */}
    {fullscreen && <div className="fixed inset-0 z-40 bg-slate-900/70 backdrop-blur-[1px] print:hidden" onClick={() => { setFullscreen(false) }} aria-hidden />}
    <div className={cn('relative min-w-0 overflow-hidden print:overflow-visible', !embedded && CARD_SURFACE[level], (!embedded && level === 'primary' && !fullscreen) ? 'bg-surface-muted/50 dark:bg-surface' : 'bg-surface dark:bg-surface-raised', fullscreen && 'fixed inset-4 z-[41] flex flex-col print:static print:inset-auto')}>
      {loading && <div className="absolute inset-x-0 top-0 z-10 h-1 animate-pulse bg-primary-600" role="progressbar" aria-label="Loading" />}
      {!fullscreen && !embedded && level === 'primary' && <div ref={claimTitleSlot} className="border-b border-line-strong empty:hidden" />}
      {/* A primary table on a page: the title band on top, a light grey body, and the toolbar, the grid and the pager together in one white card (2026-12-17). */}
      <div className={cn(cardBody && 'p-3 sm:p-4 print:p-0', !cardBody && 'contents')}>
      <div className={cn(cardBody && 'overflow-hidden rounded-xl border border-line bg-surface print:overflow-visible print:rounded-none print:border-0', !cardBody && 'contents')}>
      {!fullscreen && !embedded && level === 'primary' && <div ref={claimFilterSlot} className="border-b border-line bg-surface px-3 py-3 sm:px-4 empty:hidden print:hidden" />}
      {/* The filters use the same columns as a form (four, three, two, one by the width of the table). Their fields reserve no message line, so the space above and below the row is equal. */}
      {filters && (
        <div className={cn('@container bg-surface print:hidden', embedded ? 'pb-3' : 'border-b border-line px-3 py-3 sm:px-4')}>
          <FilterBarTightContext.Provider value>
            <div className="grid grid-cols-1 items-end gap-x-4 gap-y-3 @md:grid-cols-2 @2xl:grid-cols-3 @4xl:grid-cols-4">{filters}</div>
          </FilterBarTightContext.Provider>
        </div>
      )}
      {(searchable || columnMenu || exportFileName || toolbarActions) && (
        <div className={cn('flex flex-wrap items-center justify-between gap-3 border-b border-line bg-surface py-2 print:hidden', !embedded && 'px-3 sm:px-4')}>
          <div className="flex flex-wrap items-center gap-2">
            {exportFileName && (
              <div className="inline-flex h-8 items-center gap-0.5" role="group" aria-label="Export">
                <span className="mr-1 text-sm font-medium text-fg-muted">Export</span>
                <span className="mr-0.5 h-4 w-px bg-line" aria-hidden />
                {!hidePrint && <IconButton id={id ? `${id}Print` : undefined} label="Print" size="sm" tone="primary" icon={<Printer className="size-4" />} disabled={rows.length === 0} onClick={() => { void exportAs(printTable) }} />}
                <IconButton id={id ? `${id}ExportExcel` : undefined} label="Export To Excel" size="sm" tone="primary" icon={exporting ? <Loader2 className="size-4 animate-spin" /> : <FileSpreadsheet className="size-4" />} disabled={rows.length === 0 || exporting} onClick={() => { void exportAs(downloadXlsx) }} />
                <IconButton id={id ? `${id}ExportWord` : undefined} label="Export To Word" size="sm" tone="primary" icon={<FileWord className="size-4" />} disabled={rows.length === 0 || exporting} onClick={() => { void exportAs(downloadDocx) }} />
              </div>
            )}
            {selectedRows.length > 0 && bulkActions?.(selectedRows)}
            {toolbarActions}
          </div>
          <div className="flex w-full flex-wrap items-center gap-2 sm:w-auto sm:justify-end">
            {columnMenu && <ColumnMenu id={id} columns={table.getAllLeafColumns().filter((c) => c.getCanHide() && !c.columnDef.meta?.system)} />}
            <IconButton id={id ? `${id}Fullscreen` : undefined} label={fullscreen ? 'Exit Fullscreen' : 'Fullscreen'} size="sm" icon={fullscreen ? <Minimize2 className="size-4" /> : <Maximize2 className="size-4" />} onClick={() => { setFullscreen((v) => !v) }} className="border border-line-strong bg-surface" />
            {searchable && (
              <div className="relative w-full sm:w-80">
                <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
                <input
                  id={id ? `${id}Search` : undefined}
                  type="search"
                  aria-label="Search Table"
                  placeholder={SEARCH_PLACEHOLDER}
                  value={server ? searchText : globalFilter}
                  onChange={(e) => { if (server) setSearchText(e.target.value); else { setGlobalFilter(e.target.value) } }}
                  className="h-8 w-full rounded-lg border border-field-border bg-surface pr-3 pl-9 text-base text-fg md:text-sm placeholder:text-fg-subtle focus:border-primary-500 focus:ring-2 focus:ring-primary-500/25 focus:outline-none"
                />
              </div>
            )}
          </div>
        </div>
      )}

      {/* The box scrolls in both directions up to 70% of the screen, so the sticky header row stays in view while a long page scrolls inside it. */}
      {mobileCard ? (
        <div className={cn('space-y-2.5 py-2.5 md:hidden print:hidden', !embedded && 'px-3')}>
          {failed ? (
            <EmptyState
              title="Could Not Load"
              description={error ?? undefined}
              icon={<AlertTriangle className="size-6 text-danger-600 dark:text-danger-400" aria-hidden />}
              action={onRetry ? <Button id={id ? `${id}MobileRetry` : undefined} variant="outline" size="sm" startIcon={<RefreshCw className="size-4" />} onClick={onRetry}>Retry</Button> : undefined}
            />
          ) : loading ? (
            Array.from({ length: Math.min(effPagination.pageSize, 4) }, (_, index) => (
              <div key={index} className="rounded-xl border border-line bg-surface p-3 dark:bg-surface-raised">
                <Skeleton className="h-14 w-full" />
              </div>
            ))
          ) : rows.length === 0 ? (
            <EmptyState title={emptyTitle} description={emptyDescription} action={emptyAction} />
          ) : (
            rows.map((row, index) => {
              const prevRow = index > 0 ? rows[index - 1] : undefined
              const groupLabel = groupBy ? groupBy(row.original) : undefined
              const prevGroup = groupBy && prevRow ? groupBy(prevRow.original) : undefined
              const showGroup = groupLabel !== undefined && groupLabel !== prevGroup
              return (
                <Fragment key={row.id}>
                  {showGroup ? (
                    <div className="pt-1 text-xs font-semibold tracking-wide text-fg-muted uppercase">{groupLabel}</div>
                  ) : null}
                  <div
                    id={id ? `${id}Card${row.id}` : undefined}
                    onClick={onRowClick ? (event) => { if (!isInteractiveTarget(event.target)) onRowClick(row.original) } : undefined}
                    className={cn('rounded-xl border border-line bg-surface p-3 shadow-card transition-colors dark:bg-surface-raised', onRowClick && 'cursor-pointer hover:border-primary-300 dark:hover:border-primary-700')}
                  >
                    {mobileCard(row.original)}
                  </div>
                </Fragment>
              )
            })
          )}
        </div>
      ) : null}
      <div className={cn('py-2.5 print:p-0', mobileCard && 'hidden md:block print:block', !embedded && 'px-3 sm:px-4', fullscreen && 'flex min-h-0 flex-1 flex-col')}>
      <div className={cn('overflow-hidden rounded-xl border border-line-strong print:overflow-visible print:rounded-none print:border-0', fullscreen && 'flex min-h-0 flex-1 flex-col')}>
      <div className={cn(fitDialog ? 'max-h-[max(12rem,calc(100dvh-24rem))]' : 'max-h-[70dvh]', 'overflow-auto print:max-h-none print:overflow-visible', fullscreen && 'max-h-none min-h-0 flex-1')}>
        <table id={id} className="w-full border-collapse text-sm">
          <thead className="sticky top-0 z-[1] bg-[color-mix(in_srgb,var(--line-strong)_28%,var(--surface))] text-[13px] text-fg">
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => {
                  const sorted = header.column.getIsSorted()
                  const canSort = header.column.getCanSort()
                  const align = header.column.columnDef.meta?.align ?? 'left'
                  return (
                    <th key={header.id} scope="col" aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : undefined} className={cn('group/th border-b-2 border-r border-line-strong last:border-r-0 px-3 py-1.5 font-semibold whitespace-nowrap print:whitespace-normal', ALIGN[align], printHidden(header.column.id), header.column.id === 'actions' && ACTIONS_FIT)}>
                      {header.isPlaceholder ? null : <Tooltip content={headerTip(header.column)} triggerClassName="flex w-full">{canSort ? (
                        <button id={id ? `${id}Sort${toPascalCase(header.column.id)}` : undefined} type="button" onClick={header.column.getToggleSortingHandler()} className="flex w-full items-center justify-between gap-1.5 font-semibold hover:text-primary-700 dark:hover:text-primary-300">
                          {flexRender(header.column.columnDef.header, header.getContext())}
                          {sorted === 'asc' ? <ArrowUp className="size-3.5 text-primary-700 dark:text-primary-300" aria-hidden /> : sorted === 'desc' ? <ArrowDown className="size-3.5 text-primary-700 dark:text-primary-300" aria-hidden /> : <ArrowUpDown className="size-3.5 text-fg-subtle transition-colors group-hover/th:text-primary-700 group-focus-within/th:text-primary-700 dark:group-hover/th:text-primary-300 dark:group-focus-within/th:text-primary-300" aria-hidden />}
                        </button>
                      ) : <span className="truncate">{flexRender(header.column.columnDef.header, header.getContext())}</span>}</Tooltip>}
                    </th>
                  )
                })}
              </tr>
            ))}
          </thead>
          <tbody className="[&>tr:last-child>td]:border-b-0">
            {failed ? null : loading
              ? Array.from({ length: Math.min(effPagination.pageSize, 6) }, (_, i) => (
                  <tr key={i}>{Array.from({ length: visibleColumnCount }, (_, c) => <td key={c} className="border border-line-strong border-t-0 first:border-l-0 last:border-r-0 px-3 py-1.5"><Skeleton className="h-4 w-full max-w-40" /></td>)}</tr>
                ))
              : rows.map((row, index) => {
                  const prevRow = index > 0 ? rows[index - 1] : undefined
                  const groupLabel = groupBy ? groupBy(row.original) : undefined
                  const prevGroup = groupBy && prevRow ? groupBy(prevRow.original) : undefined
                  const showGroup = groupLabel !== undefined && groupLabel !== prevGroup
                  return (
                    <Fragment key={row.id}>
                      {showGroup ? (
                        <tr className="bg-surface-muted/75 text-xs font-semibold tracking-wide text-fg-muted uppercase dark:bg-surface-muted">
                          <td colSpan={visibleColumnCount} className="border-b border-line-strong px-3 py-1.5">{groupLabel}</td>
                        </tr>
                      ) : null}
                      <tr
                        id={id ? `${id}Row${row.id}` : undefined}
                        data-selected={row.getIsSelected() || undefined}
                        data-clickable={onRowClick ? '' : undefined}
                        tabIndex={onRowClick ? 0 : undefined}
                        onClick={onRowClick ? (event) => { if (!isInteractiveTarget(event.target)) onRowClick(row.original) } : undefined}
                        onKeyDown={onRowClick ? (event) => {
                          // Enter or Space on the row itself (not on a button, link or checkbox inside it) does what a click does.
                          if (event.target !== event.currentTarget || (event.key !== 'Enter' && event.key !== ' ')) return
                          event.preventDefault()
                          onRowClick(row.original)
                        } : undefined}
                        className={cn('bg-surface transition-colors even:bg-line-strong/10 hover:bg-line-strong/20 even:hover:bg-line-strong/20 data-selected:bg-primary-100/70 dark:even:bg-white/5 dark:hover:bg-primary-400/10 dark:even:hover:bg-primary-400/10 dark:data-selected:bg-primary-950/60', onRowClick && 'cursor-pointer focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring')}
                      >
                        {row.getVisibleCells().map((cell) => (
                          <td key={cell.id} className={cn('min-w-20 max-w-xs truncate border border-line-strong border-t-0 first:border-l-0 last:border-r-0 px-3 py-1 align-middle text-fg print:max-w-none print:whitespace-normal', ALIGN[cell.column.columnDef.meta?.align ?? 'left'], cell.column.columnDef.meta?.minWidth && MIN_WIDTH[cell.column.columnDef.meta.minWidth], printHidden(cell.column.id), cell.column.id === 'actions' && ACTIONS_FIT)}>{flexRender(cell.column.columnDef.cell, cell.getContext())}</td>
                        ))}
                      </tr>
                    </Fragment>
                  )
                })}
          </tbody>
        </table>
        {failed ? (
          <EmptyState
            title="Could Not Load"
            description={error ?? undefined}
            icon={<AlertTriangle className="size-6 text-danger-600 dark:text-danger-400" aria-hidden />}
            action={onRetry ? <Button id={id ? `${id}Retry` : undefined} variant="outline" size="sm" startIcon={<RefreshCw className="size-4" />} onClick={onRetry}>Retry</Button> : undefined}
          />
        ) : (
          !loading && rows.length === 0 && <EmptyState title={emptyTitle} description={emptyDescription} action={emptyAction} />
        )}
      </div>
      </div>
      </div>

      <DataTablePagination
        id={id}
        pageIndex={effPagination.pageIndex}
        pageSize={effPagination.pageSize}
        total={total}
        onPageChange={(pageIndex) => { table.setPageIndex(pageIndex) }}
        onPageSizeChange={(pageSize) => { table.setPagination({ pageIndex: 0, pageSize }) }}
        onRefresh={() => { void queryClient.invalidateQueries() }}
        allowAll={server ? server.allowAll === true : true}
        flush={embedded}
      />
      {footer}
      </div>
      </div>
    </div>
    </>
  )
}

/** The tooltip text of a column header (the EventGive / Donor look, 2026-12-04): its title, so a caption cut short shows in full; the selection and actions columns are named. */
const headerTip = <T,>(column: Column<T, unknown>): string => {
  if (column.id === 'select') return 'Select All Rows'
  if (column.id === 'actions') return 'Actions'
  return columnTitle(column)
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
            <button id={id ? `${id}ColumnsShowAll` : undefined} type="button" disabled={hiddenCount === 0} onClick={() => { columns.forEach((column) => { column.toggleVisibility(true) }) }} className="inline-flex items-center gap-1.5 rounded-md text-xs text-primary-600 hover:underline disabled:cursor-not-allowed disabled:opacity-50 dark:text-primary-300">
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
                    className={cn('relative inline-flex h-4 w-7 shrink-0 before:absolute before:-inset-y-1 before:inset-x-0 items-center rounded-full transition-colors disabled:cursor-not-allowed disabled:opacity-50', visible ? 'bg-primary-600 dark:bg-primary-400' : 'bg-field-border')}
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
