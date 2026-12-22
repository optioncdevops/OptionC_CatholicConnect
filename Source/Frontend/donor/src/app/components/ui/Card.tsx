import { createContext, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** The three layers of a screen: a primary card holds a whole section, a secondary card a group inside it, a tertiary card one item inside that. */
export type CardLevel = 'primary' | 'secondary' | 'tertiary'

/** The level a table drawn without its own `level` takes: `primary` on a page, `secondary` inside a `PagePanel` (the page is then one panel and its blocks are secondary cards, F-28). */
export const CardLevelContext = createContext<CardLevel>('primary')

/**
 * Surface of each level (the form section and the data table use the same looks, so every screen layers the same way): primary is the white raised
 * surface, secondary a soft tint without a shadow, tertiary a white tile with a lighter border.
 */
export const CARD_SURFACE: Record<CardLevel, string> = {
  primary: 'rounded-xl border border-line bg-surface shadow-card dark:bg-surface-raised',
  secondary: 'rounded-lg border border-line bg-surface-muted/60 dark:bg-surface',
  tertiary: 'rounded-lg border border-line/70 bg-surface dark:bg-surface-raised',
}

/** Inner spacing of each level: the padding of the body, the padding of the header and the title style. */
export const CARD_SPACING: Record<CardLevel, { body: string; header: string; title: string }> = {
  primary: { body: 'px-4 py-3', header: 'px-4 py-2.5', title: 'text-base font-semibold text-fg' },
  secondary: { body: 'p-3', header: 'px-3 py-2', title: 'text-sm font-semibold text-fg' },
  tertiary: { body: 'p-3', header: 'px-3 py-2', title: 'text-sm font-medium text-fg' },
}

export interface CardProps {
  /** Id of the card (`cardParishSummary`). */
  id?: string
  title?: ReactNode
  description?: ReactNode
  /** Right side of the header: buttons, a badge, a menu. */
  actions?: ReactNode
  footer?: ReactNode
  /** Remove the body padding (a table or a list fills the card). */
  flush?: boolean
  /** Mark the card as the chosen one of a set (an accent border and ring), for example the selected template among its siblings. */
  highlighted?: boolean
  children?: ReactNode
  className?: string
}

interface CardShellProps extends CardProps {
  level: CardLevel
}

function CardShell({ level, id, title, description, actions, footer, flush, highlighted, children, className }: CardShellProps) {
  const hasHeader = title || description || actions
  // No body (a collapsed section passes no children): the card is its header only, without an empty padded strip under it.
  const hasBody = children !== undefined && children !== null && children !== false
  const space = CARD_SPACING[level]
  const Heading = level === 'primary' ? 'h2' : level === 'secondary' ? 'h3' : 'h4'
  return (
    <section id={id} className={cn('min-w-0', CARD_SURFACE[level], highlighted && 'border-primary-500 ring-2 ring-primary-500/30 dark:border-primary-400 dark:ring-primary-400/30', className)}>
      {hasHeader && (
        <header className={cn('flex items-start justify-between gap-3', hasBody && 'border-b border-line', space.header)}>
          <div className="min-w-0">
            {/* A long word without a space (a title typed as one string) breaks inside the card instead of running past its edge. */}
            {title && <Heading className={cn(space.title, '[overflow-wrap:anywhere]')}>{title}</Heading>}
            {description && <p className="mt-0.5 text-sm text-fg-muted [overflow-wrap:anywhere]">{description}</p>}
          </div>
          {actions && <div className="flex shrink-0 items-center gap-2">{actions}</div>}
        </header>
      )}
      {hasBody && <div className={cn(!flush && space.body)}>{children}</div>}
      {footer && <footer className={cn('border-t border-line', space.header)}>{footer}</footer>}
    </section>
  )
}

/** The card of a whole section of a screen (a form, a list, a chart). Never put it inside another card. */
export function PrimaryCard(props: CardProps) {
  return <CardShell level="primary" {...props} />
}

/** A group inside a primary card (a block of related fields, a side panel). */
export function SecondaryCard(props: CardProps) {
  return <CardShell level="secondary" {...props} />
}

/** One item inside a secondary card (a summary tile, a list entry, a small fact box). */
export function TertiaryCard(props: CardProps) {
  return <CardShell level="tertiary" {...props} />
}
