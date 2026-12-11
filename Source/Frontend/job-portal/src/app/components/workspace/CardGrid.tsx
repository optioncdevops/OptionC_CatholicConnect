import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** How many of the twelve columns a card takes from a wide screen up (below it the card takes the whole row; `3` takes half a row on a tablet). */
export type CardSpan = '3' | '4' | '5' | '6' | '7' | '12'

const SPAN: Record<CardSpan, string> = {
  '3': 'col-span-12 sm:col-span-6 xl:col-span-3',
  '4': 'col-span-12 xl:col-span-4',
  '5': 'col-span-12 xl:col-span-5',
  '6': 'col-span-12 xl:col-span-6',
  '7': 'col-span-12 xl:col-span-7',
  '12': 'col-span-12',
}

/** The twelve-column grid of the dashboard cards. Rows are as tall as their tallest card only for a cell marked `stretch`; every other card keeps its own height. */
export function CardGrid({ children }: { children: ReactNode }) {
  return <div className="grid grid-cols-12 items-start gap-4">{children}</div>
}

export interface CardCellProps {
  span: CardSpan
  /** Fill the row height (the four count cards, so they are the same size whatever their content). */
  stretch?: boolean
  children: ReactNode
}

/** One cell of the card grid. */
export function CardCell({ span, stretch, children }: CardCellProps) {
  return <div className={cn('min-w-0', SPAN[span], stretch && 'self-stretch [&>*]:h-full')}>{children}</div>
}