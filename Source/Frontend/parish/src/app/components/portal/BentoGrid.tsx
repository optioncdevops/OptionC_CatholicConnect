import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** How many of the twelve columns a cell takes from a wide screen (1280 px) up; below that every cell is one full-width row, or half a row from a tablet when `half` is set. */
export type BentoSpan = 3 | 4 | 5 | 6 | 7 | 8 | 12

const SPAN: Record<BentoSpan, string> = {
  3: 'xl:col-span-3', 4: 'xl:col-span-4', 5: 'xl:col-span-5', 6: 'xl:col-span-6', 7: 'xl:col-span-7', 8: 'xl:col-span-8', 12: 'xl:col-span-12',
}

/** The asymmetrical grid of a bento page: one column on a phone, two from a tablet and twelve from a wide screen, with one even gap. A cell stretches its card to the height of the row. */
export function BentoGrid({ children }: { children: ReactNode }) {
  return <div className="grid grid-cols-1 gap-3 sm:gap-4 md:grid-cols-2 xl:grid-cols-12">{children}</div>
}

/** One cell of a `BentoGrid`: `span` columns of twelve on a wide screen; `half` makes it half a row on a tablet (otherwise a full row). */
export function BentoCell({ span = 12, half, fit, children }: { span?: BentoSpan; half?: boolean; /** The card takes the height of its own content instead of the row's. */ fit?: boolean; children?: ReactNode }) {
  return <div className={cn('flex min-w-0 flex-col', fit ? 'self-start' : '*:flex-1', half ? 'md:col-span-1' : 'md:col-span-2', SPAN[span])}>{children}</div>
}
