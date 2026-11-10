import { useId } from 'react'
import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-react'
import { appConfig } from '@app/config/app.config'
import { IconButton } from '@app/components/ui/IconButton'
import { toPositiveInt } from '@app/utilities/valueConvert'

export interface DataTablePaginationProps {
  /** Id of the table (`tblUsers`): the bar is `{id}Pagination`, the page size select `{id}PageSize` and the buttons `{id}First`, `{id}Previous`, `{id}Next` and `{id}Last`. */
  id?: string
  pageIndex: number
  pageSize: number
  total: number
  onPageChange: (pageIndex: number) => void
  onPageSizeChange: (pageSize: number) => void
}

export function DataTablePagination({ id, pageIndex, pageSize, total, onPageChange, onPageSizeChange }: DataTablePaginationProps) {
  const autoId = useId()
  const sizeId = id ? `${id}PageSize` : `${autoId}-page-size`
  const pageCount = Math.max(1, Math.ceil(total / pageSize))
  const from = total === 0 ? 0 : pageIndex * pageSize + 1
  const to = Math.min(total, (pageIndex + 1) * pageSize)
  return (
    <div id={id ? `${id}Pagination` : undefined} className="flex flex-col items-center justify-between gap-3 border-t border-line px-4 py-3 text-sm text-fg-muted sm:flex-row">
      <div className="flex items-center gap-2">
        <label htmlFor={sizeId}>Rows per page</label>
        <select id={sizeId} value={pageSize} onChange={(e) => { onPageSizeChange(toPositiveInt(e.target.value) ?? pageSize) }} className="h-8 rounded-md border border-line-strong bg-surface px-2 text-fg">
          {appConfig.pageSizes.map((n) => <option key={n} value={n}>{n}</option>)}
        </select>
      </div>
      <p aria-live="polite">{from}-{to} of {total}</p>
      <div className="flex items-center gap-1">
        <IconButton id={id ? `${id}First` : undefined} size="sm" label="First Page" icon={<ChevronsLeft className="size-4" />} disabled={pageIndex === 0} onClick={() => { onPageChange(0) }} />
        <IconButton id={id ? `${id}Previous` : undefined} size="sm" label="Previous Page" icon={<ChevronLeft className="size-4" />} disabled={pageIndex === 0} onClick={() => { onPageChange(pageIndex - 1) }} />
        <span className="px-2 text-fg">Page {pageIndex + 1} of {pageCount}</span>
        <IconButton id={id ? `${id}Next` : undefined} size="sm" label="Next Page" icon={<ChevronRight className="size-4" />} disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageIndex + 1) }} />
        <IconButton id={id ? `${id}Last` : undefined} size="sm" label="Last Page" icon={<ChevronsRight className="size-4" />} disabled={pageIndex >= pageCount - 1} onClick={() => { onPageChange(pageCount - 1) }} />
      </div>
    </div>
  )
}
