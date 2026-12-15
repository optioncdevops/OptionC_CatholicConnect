import type { ElementType, HTMLAttributes, ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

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
  5: 'grid-cols-1 sm:grid-cols-2 lg:grid-cols-5',
  kpi: 'grid-cols-2 xl:grid-cols-4',
  'cards-3': 'grid-cols-1 md:grid-cols-2 xl:grid-cols-3',
  'kpi-5': 'grid-cols-2 lg:grid-cols-3 2xl:grid-cols-5',
  'kpi-6': 'grid-cols-1 sm:grid-cols-2 md:grid-cols-3 2xl:grid-cols-6',
  '2-1': 'grid-cols-1 lg:grid-cols-3 [&>:first-child]:lg:col-span-2',
  '1-2': 'grid-cols-1 lg:grid-cols-3 [&>:last-child]:lg:col-span-2',
}

/** Responsive grid: `cols` is the column count from a large screen up; it collapses on a phone. */
export function Grid({ cols = 2, gap = 4, children, ...rest }: Omit<BoxProps, 'align' | 'justify' | 'as'> & { cols?: keyof typeof COLS }) {
  return <div className={cn('grid', COLS[cols], GAP[gap])} {...rest}>{children}</div>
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
 * The filter row above a list or a form (Unified Directory look): the controls side by side, three to a row on a large screen (two on a
 * medium one, one on a phone; `cols={4}` makes it four to a row on a large screen), each filling its column and lined up on the bottom edge of its field. No card around it.
 */
export function FilterBar({ cols = 3, children }: { cols?: 3 | 4; children?: ReactNode }) {
  return <div className={`grid grid-cols-1 items-end gap-3 md:grid-cols-2 ${cols === 4 ? 'lg:grid-cols-4' : 'lg:grid-cols-3'}`}>{children}</div>
}

/** A button or a short note in a `FilterBar` cell, as high as a field (36 px) and lifted by the line every field reserves for its message (22 px: the 6 px gap and the 16 px line), so it lines up with the input boxes beside it. */
export function FilterAction({ children, inline }: { children?: ReactNode; /** For a note beside a control that has no message line under it (the filter row of a table): no lift, and as wide as its text instead of the filter column width. */ inline?: boolean }) {
  return inline ? <div data-auto-width className="flex h-9 items-center gap-2">{children}</div> : <div className="mb-5.5 flex h-9 items-center gap-2">{children}</div>
}

/** A centred column of a readable width for a short page (a sign-in form, a confirmation): the content never stretches across a wide screen. */
export function NarrowColumn({ children }: { children?: ReactNode }) {
  return <div className="mx-auto flex w-full max-w-2xl flex-col gap-4">{children}</div>
}

Show.displayName = 'Show'
