import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/**
 * Content feeds side by side inside one panel: each child is a column with a thin vertical rule between neighbours from a laptop up, and a thin horizontal rule between them when they stack. The number of
 * columns follows the children (two or three), so a feed the role may not see leaves no empty column.
 */
export function FeedColumns({ id, children, count }: { id?: string; children?: ReactNode; /** How many feeds are drawn (1 to 3); the grid has that many columns from a laptop up. */ count: number }) {
  return (
    <div
      id={id}
      className={cn(
        'grid grid-cols-1 gap-6 [&>*+*]:border-t [&>*+*]:border-line [&>*+*]:pt-6',
        count >= 3 ? 'lg:grid-cols-3' : count === 2 ? 'lg:grid-cols-2' : 'lg:grid-cols-1',
        'lg:gap-0 lg:[&>*]:px-6 lg:[&>*:first-child]:pl-0 lg:[&>*:last-child]:pr-0 lg:[&>*+*]:border-t-0 lg:[&>*+*]:border-l lg:[&>*+*]:pt-0',
      )}
    >
      {children}
    </div>
  )
}
