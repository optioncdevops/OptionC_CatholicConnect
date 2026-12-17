import { useId, type ReactNode } from 'react'
import { useIsFetching } from '@tanstack/react-query'
import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight, RefreshCw } from '@app/components/icons/fontAwesome'
import { appConfig } from '@app/config/app.config'
import { cn } from '@app/utilities/cn'
import { Tooltip } from '@app/components/ui/Tooltip'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { Select } from '@app/components/formControls'

export interface DataTablePaginationProps {
  /** Id of the table (`tblUsers`): the bar is `{id}Pagination`, the page size select `{id}PageSize` and the buttons `{id}First`, `{id}Previous`, `{id}Next`, `{id}Last` and `{id}Refresh`. */
  id?: string
  pageIndex: number
  pageSize: number
  total: number
  onPageChange: (pageIndex: number) => void
  onPageSizeChange: (pageSize: number) => void
  /** Adds the Refresh button at the end of the bar; the button is off while data is loading, so repeated clicks send no second request. */
  onRefresh?: () => void
}

/** The rounded page buttons of the bar (Unified Directory look): 28 px high, a circle for an icon, a pill for a word. */
const PAGE_BUTTON =
  'inline-flex h-7 items-center justify-center gap-1.5 rounded-full border border-field-border bg-surface text-xs text-fg-muted transition-colors hover:bg-surface-muted hover:text-fg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 disabled:pointer-events-none disabled:opacity-50'

function PageButton({ id, label, icon, text, disabled, onClick }: { id?: string; label: string; icon: ReactNode; text?: string; disabled?: boolean; onClick: () => void }) {
  return (
    <Tooltip text={label}>
      <button id={id} type="button" aria-label={label} disabled={disabled} onClick={onClick} className={cn(PAGE_BUTTON, text ? 'w-7 sm:w-auto sm:px-3' : 'w-7')}>
        {icon}
        {text && <span className="hidden sm:inline">{text}</span>}
      </button>
    </Tooltip>
  )
}

/** The page sizes of the Rows Per Page select, from the app settings. */
const PAGE_SIZE_OPTIONS = appConfig.pageSizes.map((n) => ({ value: String(n), label: String(n) }))

export function DataTablePagination({ id, pageIndex, pageSize, total, onPageChange, onPageSizeChange, onRefresh }: DataTablePaginationProps) {
  const autoId = useId()
  const sizeId = id ? `${id}PageSize` : `${autoId}-page-size`
  const loading = useIsFetching() > 0
  const pageCount = Math.max(1, Math.ceil(total / pageSize))
  return (
    <div id={id ? `${id}Pagination` : undefined} className="flex flex-col gap-2 border-t border-line bg-surface px-3 py-2 text-xs sm:px-4 text-fg-muted sm:flex-row sm:items-center sm:justify-between print:hidden">
      <div className="flex flex-wrap items-center gap-2">
        <span aria-hidden>Rows Per Page</span>
        <div className="w-20">
          <Select id={sizeId} label="Rows Per Page" hideLabel compact clearable={false} searchable={false} options={PAGE_SIZE_OPTIONS} value={String(pageSize)} onChange={(value) => { onPageSizeChange(toPositiveInt(value ?? '') ?? pageSize) }} />
        </div>
        <span aria-live="polite">Rows: {total} • Page {pageIndex + 1} of {pageCount}</span>
      </div>
      <div className="flex flex-wrap items-center gap-1">
        {pageCount > 1 && (
          <>
          <PageButton id={id ? `${id}First` : undefined} label="First Page" icon={<ChevronsLeft className="size-3.5" />} disabled={pageIndex === 0} onClick={() => { onPageChange(0) }} />
          <PageButton id={id ? `${id}Previous` : undefined} label="Previous Page" icon={<ChevronLeft className="size-3.5" />} text="Prev" disabled={pageIndex === 0} onClick={() => { onPageChange(pageIndex - 1) }} />
          <PageButton id={id ? `${id}Next` : undefined} label="Next Page" icon={<ChevronRight className="size-3.5" />} text="Next" disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageIndex + 1) }} />
          <PageButton id={id ? `${id}Last` : undefined} label="Last Page" icon={<ChevronsRight className="size-3.5" />} disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageCount - 1) }} />
          </>
        )}
        {onRefresh && <PageButton id={id ? `${id}Refresh` : undefined} label="Refresh" icon={<RefreshCw className="size-3.5" />} text="Refresh" disabled={loading} onClick={onRefresh} />}
      </div>
    </div>
  )
}
