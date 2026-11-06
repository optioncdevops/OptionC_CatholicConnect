import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { IconButton } from '@app/components/ui/IconButton'

export interface DataTablePaginationProps {
  pageIndex: number
  pageSize: number
  total: number
  onPageChange: (pageIndex: number) => void
  onPageSizeChange: (pageSize: number) => void
}

export function DataTablePagination({ pageIndex, pageSize, total, onPageChange, onPageSizeChange }: DataTablePaginationProps) {
  const pageCount = Math.max(1, Math.ceil(total / pageSize))
  const from = total === 0 ? 0 : pageIndex * pageSize + 1
  const to = Math.min(total, (pageIndex + 1) * pageSize)
  return (
    <div className="flex flex-col items-center justify-between gap-3 border-t border-line px-4 py-3 text-sm text-fg-muted sm:flex-row">
      <div className="flex items-center gap-2">
        <label htmlFor="page-size">Rows per page</label>
        <select id="page-size" value={pageSize} onChange={(e) => { onPageSizeChange(Number(e.target.value)) }} className="h-8 rounded-md border border-line-strong bg-surface px-2 text-fg">
          {appConfig.pageSizes.map((n) => <option key={n} value={n}>{n}</option>)}
        </select>
      </div>
      <p aria-live="polite">{from}-{to} of {total}</p>
      <div className="flex items-center gap-1">
        <IconButton size="sm" label="First page" icon={<ChevronsLeft className="size-4" />} disabled={pageIndex === 0} onClick={() => { onPageChange(0) }} />
        <IconButton size="sm" label="Previous page" icon={<ChevronLeft className="size-4" />} disabled={pageIndex === 0} onClick={() => { onPageChange(pageIndex - 1) }} />
        <span className="px-2 text-fg">Page {pageIndex + 1} of {pageCount}</span>
        <IconButton size="sm" label="Next page" icon={<ChevronRight className="size-4" />} disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageIndex + 1) }} />
        <IconButton size="sm" label="Last page" icon={<ChevronsRight className="size-4" />} disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageCount - 1) }} />
      </div>
    </div>
  )
}
