import { useSyncExternalStore, type ElementType, type HTMLAttributes, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@app/utilities/cn'
import { FilterBarFitContext, FilterBarTightContext, useFilterBarTight } from './filterBarFit'
import { pageFilterSlot } from './pageHeaderSlot'

/**
 * Layout and typography primitives. Pages in `src/modules` use these instead of raw HTML elements, so spacing and type scale
 * stay in one place (frontend-standards F-6).
 */
export type Space = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 8 | 10

const GAP: Record<Space, string> = { 0: 'gap-0', 1: 'gap-1', 2: 'gap-2', 3: 'gap-3', 4: 'gap-4', 5: 'gap-3.5', 6: 'gap-4', 8: 'gap-8', 10: 'gap-10' }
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

/** A `Row` child that takes the width left over by its siblings (a field beside its buttons). */
export function Grow({ children }: { children?: ReactNode }) {
  return <div className="min-w-0 flex-1">{children}</div>
}

const COLS = {
  1: 'grid-cols-1',
  2: 'grid-cols-1 sm:grid-cols-2',
  3: 'grid-cols-1 sm:grid-cols-2 lg:grid-cols-3',
  4: 'grid-cols-1 sm:grid-cols-2 lg:grid-cols-4',
  5: 'grid-cols-2 md:grid-cols-3 lg:grid-cols-5',
  6: 'grid-cols-2 md:grid-cols-3 xl:grid-cols-6',
  kpi: 'grid-cols-2 xl:grid-cols-4',
  'cards-3': 'grid-cols-1 md:grid-cols-2 xl:grid-cols-3',
  'kpi-5': 'grid-cols-2 lg:grid-cols-3 2xl:grid-cols-5',
  '2-1': 'grid-cols-1 lg:grid-cols-3 [&>:first-child]:lg:col-span-2',
  '1-2': 'grid-cols-1 lg:grid-cols-3 [&>:last-child]:lg:col-span-2',
  /** Two equal columns only from a large (`pair-lg`) or wide (`pair-xl`) screen up, for wide detail cards side by side (the Donor Details dialog pattern, 2026-12-04). */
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

const TEXT_SIZE = { xs: 'text-xs', sm: 'text-sm', md: 'text-base', lg: 'text-lg', xl: 'text-xl', '2xl': 'text-2xl' }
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
  as?: 'p' | 'span' | 'strong' | 'code' | 'h1' | 'h2' | 'h3'
  children?: ReactNode
}

export function Text({ id, size = 'sm', tone = 'default', weight = 'normal', mono, breakWords, as: Tag = 'p', children }: TextProps) {
  return <Tag id={id} className={cn('font-sans', TEXT_SIZE[size], TEXT_TONE[tone], WEIGHT[weight], mono && 'font-mono', breakWords && '[overflow-wrap:anywhere]')}>{children}</Tag>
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
/** A name that survives minification, so `Form` can recognise a `Show` even after a hot reload gave the page another copy of the component. */
Show.displayName = 'Show'

/**
 * The filter row of a list or a form (Unified Directory look; on a page with a table panel it is drawn inside the panel under the page title): the controls side by side, three to a row on a large screen (two on a
 * medium one, one on a phone), each filling its column and lined up on the bottom edge of its field. No card around it.
 */
export function FilterBar({ children, fit = false, tight = false, wide = false, fill = false, even = false }: {
  children?: ReactNode
  /** The fields reserve a short message line (8 px, not 20 px) under the control, so the row has only a small space beneath it (a filter row has no field messages). */
  tight?: boolean
  /** Each control takes the width of its longest text (a `Select` measures its label, placeholder and options) and the controls sit side by side from the left; full width on a phone. */
  fit?: boolean
  /** One row from a large screen, weighted: the first and third filters wide, the second narrow (a year, a term, a date) and the button at its own width, so a row of three filters and their button stays on one line. */
  wide?: boolean
  /** The controls share the row evenly and grow to its end (as many as fit at a readable width, the rest on the next line); full width on a phone. */
  fill?: boolean
  /** The controls take one equal, moderate width each (16 rem) from the left, the rest of the row left empty; full width on a phone. */
  even?: boolean
}) {
  const slot = useSyncExternalStore(pageFilterSlot.subscribe, pageFilterSlot.get)
  const bar = fit
    ? <FilterBarFitContext.Provider value><div className="flex flex-col gap-4 sm:flex-row sm:flex-wrap sm:items-end">{children}</div></FilterBarFitContext.Provider>
    : even
      ? <div className="grid grid-cols-1 items-end gap-4 sm:grid-cols-[repeat(auto-fill,16rem)]">{children}</div>
    : fill
      ? <div className="grid grid-cols-1 items-end gap-4 sm:grid-cols-[repeat(auto-fit,minmax(11rem,1fr))]">{children}</div>
    : <div className={cn('grid grid-cols-1 items-end gap-4 md:grid-cols-2 md:[&>[data-date-range]]:col-span-2', wide ? 'lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)_minmax(0,2fr)_auto]' : 'lg:grid-cols-3 xl:grid-cols-4')}>{children}</div>
  // On a page with a table panel the bar is drawn inside the panel, under the title, so the filters belong to the table; otherwise it stays where it is written.
  // A bar drawn inside a table card (the slot) always has the compact spacing, so the space above and below it is equal.
  const tightBar = tight || slot ? <FilterBarTightContext.Provider value><div className={slot ? undefined : 'pb-3'}>{bar}</div></FilterBarTightContext.Provider> : bar
  return slot ? createPortal(tightBar, slot) : tightBar
}

/** A button or a short note in a `FilterBar` cell (or beside the controls of a table filter row, where it keeps its own width), as high as a field (36 px) and lifted by the line every field reserves for its message (26 px), so it lines up with the input boxes beside it. */
export function FilterAction({ children, flush = false }: { children?: ReactNode; /** True beside controls that reserve no message line (a date picker in a table filter row): no lift, and as high as a field (40 px) so the button's bottom edge is the field's. */ flush?: boolean }) {
  const tight = useFilterBarTight()
  return <div data-auto-width className={cn('flex items-center gap-2', flush ? 'h-10' : tight ? 'mb-3.5 h-10' : 'mb-6.5 h-9')}>{children}</div>
}
