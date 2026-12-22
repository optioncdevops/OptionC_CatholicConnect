import { useSyncExternalStore, type ElementType, type HTMLAttributes, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'
import { pageFilterSlot } from './pageHeaderSlot'

/**
 * Layout and typography primitives. Pages in `src/modules` use these instead of raw HTML elements, so spacing and type scale
 * stay in one place (frontend-standards F-6).
 */
export type Space = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 10

const GAP: Record<Space, string> = { 0: 'gap-0', 1: 'gap-1', 2: 'gap-2', 3: 'gap-3', 4: 'gap-4', 5: 'gap-5', 6: 'gap-6', 8: 'gap-8', 10: 'gap-10' }
const ALIGN = { start: 'items-start', center: 'items-center', end: 'items-end', stretch: 'items-stretch', baseline: 'items-baseline' }
const JUSTIFY = { start: 'justify-start', center: 'justify-center', end: 'justify-end', between: 'justify-between' }

interface BoxProps extends Omit<HTMLAttributes<HTMLElement>, 'className' | 'style'> {
  gap?: Space
  align?: keyof typeof ALIGN
  justify?: keyof typeof JUSTIFY
  as?: ElementType
  children?: ReactNode
}

/** Vertical stack. */
export function Stack({ gap = 4, align, justify, as: Tag = 'div', children, ...rest }: BoxProps) {
  return <Tag className={cn('flex flex-col', GAP[gap], align && ALIGN[align], justify && JUSTIFY[justify])} {...rest}>{children}</Tag>
}

/** Horizontal row; `wrap` lets it flow to a second line on a narrow screen. */
export function Row({ gap = 3, align = 'center', justify, wrap, as: Tag = 'div', children, ...rest }: BoxProps & { wrap?: boolean }) {
  return <Tag className={cn('flex', wrap && 'flex-wrap', GAP[gap], ALIGN[align], justify && JUSTIFY[justify])} {...rest}>{children}</Tag>
}

const COLS = {
  1: 'grid-cols-1',
  2: 'grid-cols-1 sm:grid-cols-2',
  3: 'grid-cols-1 sm:grid-cols-2 lg:grid-cols-3',
  4: 'grid-cols-1 sm:grid-cols-2 lg:grid-cols-4',
  kpi: 'grid-cols-2 xl:grid-cols-4',
  'cards-3': 'grid-cols-1 md:grid-cols-2 xl:grid-cols-3',
  'kpi-5': 'grid-cols-2 lg:grid-cols-3 2xl:grid-cols-5',
  /** A picker and four figures in one row from xl (Donor Giving / Invited Tree, 2026-11-25). */
  'picker-kpi': 'grid-cols-1 xl:grid-cols-[minmax(0,1fr)_minmax(0,4fr)]',
  '2-1': 'grid-cols-1 lg:grid-cols-3 [&>:first-child]:lg:col-span-2',
  '1-2': 'grid-cols-1 lg:grid-cols-3 [&>:last-child]:lg:col-span-2',
  /** Two equal columns only from a large (`pair-lg`) or wide (`pair-xl`) screen up, for wide cards side by side (Donor Details dialog, 2026-12-03). */
  'pair-lg': 'grid-cols-1 lg:grid-cols-2',
  'pair-xl': 'grid-cols-1 xl:grid-cols-2',
}

/** Responsive grid: `cols` is the column count from a large screen up; it collapses on a phone. */
export function Grid({ cols = 2, gap = 4, align, children, ...rest }: Omit<BoxProps, 'justify' | 'as'> & { cols?: keyof typeof COLS }) {
  return <div className={cn('grid', COLS[cols], GAP[gap], align && ALIGN[align])} {...rest}>{children}</div>
}

/** A grid item spanning the whole row. */
export function FullRow({ children }: { children?: ReactNode }) {
  return <div className="col-span-full">{children}</div>
}

export function Divider({ label }: { label?: string }) {
  return label ? (
    <div className="flex items-center gap-3 text-xs font-medium tracking-wide text-fg-subtle uppercase">
      <span className="h-px flex-1 bg-line" />
      {label}
      <span className="h-px flex-1 bg-line" />
    </div>
  ) : (
    <hr className="border-line" />
  )
}

const TEXT_SIZE = { xs: 'text-xs', sm: 'text-sm', md: 'text-base', lg: 'text-lg' }
const TEXT_TONE = { default: 'text-fg', muted: 'text-fg-muted', subtle: 'text-fg-subtle', danger: 'text-danger-600', success: 'text-success-600', primary: 'text-primary-600 dark:text-primary-300' }
const WEIGHT = { normal: 'font-normal', medium: 'font-medium', semibold: 'font-semibold', bold: 'font-bold' }

export interface TextProps {
  id?: string
  size?: keyof typeof TEXT_SIZE
  tone?: keyof typeof TEXT_TONE
  weight?: keyof typeof WEIGHT
  mono?: boolean
  /** Break a long unbroken word (an e-mail address, a URL) inside the box instead of running past it. */
  breakWords?: boolean
  as?: 'p' | 'span' | 'strong' | 'code'
  children?: ReactNode
}

export function Text({ id, size = 'sm', tone = 'default', weight = 'normal', mono, breakWords, as: Tag = 'p', children }: TextProps) {
  return <Tag id={id} className={cn(TEXT_SIZE[size], TEXT_TONE[tone], WEIGHT[weight], mono && 'font-mono', breakWords && '[overflow-wrap:anywhere]')}>{children}</Tag>
}

const HEADING = { 1: 'text-2xl font-bold tracking-tight', 2: 'text-xl font-semibold tracking-tight', 3: 'text-base font-semibold', 4: 'text-sm font-semibold' }

export function Heading({ id, level = 2, children }: { id?: string; level?: 1 | 2 | 3 | 4; children?: ReactNode }) {
  const Tag = `h${level}` as 'h1'
  return <Tag id={id} className={cn('text-fg', HEADING[level])}>{children}</Tag>
}

/** Renders `children` only when `when` is true (keeps pages free of `&&` chains). */
export function Show({ when, fallback = null, children }: { when: unknown; fallback?: ReactNode; children?: ReactNode }) {
  return <>{when ? children : fallback}</>
}

/**
 * The filter row above a list or a form (Unified Directory look): the controls side by side, four to a row on a wide screen (three on a
 * large one, two on a medium one, one on a phone), each filling its column and lined up on the top edge of its label (the buttons on the bottom edge of the input boxes). On a page
 * with a table panel it is drawn inside that panel under the title (the table's filter slot); otherwise inline, with no card around it.
 */
export function FilterBar({ actions, children }: { actions?: ReactNode; children?: ReactNode }) {
  // Donor (2026-11-25): four filters per row from a wide screen (xl) up, three on a large one, two on a tablet, on every page.
  // `actions` (Donor, 2026-11-25): the buttons of the filters, in the cell right after the last filter (the first cell of the next row when
  // that row is full), at its start and lined up with the input boxes; on a phone a row of their own. A filter field reserves no message line
  // (2026-12-02, the diocese form controls), so the cell is as high as the input box (40 px), sits at the bottom of its row and is not lifted: its bottom edge is the box's. The fields
  // line up at the top, so their labels share one line even beside a shorter control (a radio group).
  // Donor (2026-12-03, owner: "filters should be inside the title card"): on a page with a table panel the bar is drawn inside that panel, under the
  // title, so the filters belong to the table (as in diocese, parish and parish-acutis); otherwise it stays where it is written.
  const slot = useSyncExternalStore(pageFilterSlot.subscribe, pageFilterSlot.get)
  const bar = (
    <div className="grid grid-cols-1 items-start gap-4 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 md:[&>[data-date-range]]:col-span-2">
      {children}
      {actions && <div className="flex min-h-10 flex-wrap items-center gap-2 self-end">{actions}</div>}
    </div>
  )
  return slot ? createPortal(bar, slot) : bar
}

/** A button or a short note in a `FilterBar` cell, as high as an input box (40 px), so it lines up with the input boxes beside it (a filter field reserves no message line). */
export function FilterAction({ children }: { children?: ReactNode }) {
  return <div className="flex h-10 items-center gap-2">{children}</div>
}

Show.displayName = 'Show'
