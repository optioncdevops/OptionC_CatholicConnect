import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

export interface StatBlockItem {
  /** Id of the block link (`lnkStatStaff`); required with `to`. */
  id?: string
  label: string
  value: string
  icon: ReactNode
  /** Route of the module behind the figure: the cell becomes a link. */
  to?: string
  /** The figure is zero or unknown: drawn in the muted colour. */
  muted?: boolean
}

export interface StatBlocksProps {
  items: StatBlockItem[]
  /** Columns from a wide screen up (two on a phone, three on a tablet when there are five). */
  columns: 4 | 5
}

const GRID = { 4: 'grid-cols-2 xl:grid-cols-4', 5: 'grid-cols-2 sm:grid-cols-3 xl:grid-cols-5' } as const

/** An open strip of counts with no boxes: each cell is a quiet icon and label over a large figure, cells split by thin vertical lines from 1280 px; a cell that has a page is a link that tints on hover. */
export function StatBlocks({ items, columns }: StatBlocksProps) {
  return (
    <ul className={cn('grid gap-x-2 gap-y-6 xl:gap-x-0 xl:gap-y-0 xl:divide-x xl:divide-line/70', GRID[columns])}>
      {items.map((item) => {
        const body = (
          <>
            <span className="flex items-center gap-2 text-sm font-medium text-fg-muted">
              <span className="flex text-primary-500 dark:text-primary-300 [&>svg]:size-[1.125rem]" aria-hidden>{item.icon}</span>
              {item.label}
            </span>
            <span className={cn('mt-2 block text-4xl leading-10 font-semibold tracking-tight tabular-nums', item.muted ? 'text-fg-muted' : 'text-fg')}>{item.value}</span>
          </>
        )
        const cell = 'block h-full rounded-lg px-3 py-1 xl:rounded-none xl:px-5'
        return (
          <li key={item.label} className="xl:first:[&>*]:pl-0">
            {item.to ? <Link id={item.id} to={item.to} className={cn(cell, 'transition-colors hover:bg-primary-50/70 motion-reduce:transition-none dark:hover:bg-primary-950/40')}>{body}</Link> : <div className={cell}>{body}</div>}
          </li>
        )
      })}
    </ul>
  )
}
