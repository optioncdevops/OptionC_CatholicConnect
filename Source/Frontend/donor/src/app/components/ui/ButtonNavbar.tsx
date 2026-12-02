import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import { Button, type ButtonSize } from './Button'

export interface ButtonNavbarItem<K extends string = string> {
  key: K
  /** Id of the button (`btnCfrSyncKindDiocese`). Left out, the button has no id. */
  id?: string
  label: ReactNode
  /** A small icon at the end of the label, drawn in the accent (gold) colour. */
  icon?: ReactNode
  disabled?: boolean
}

export interface ButtonNavbarProps<K extends string> {
  /** Id of the row of buttons (`navCfrSyncKind`). */
  id?: string
  /** Names the group for a screen reader ("Choose View"). */
  ariaLabel: string
  items: ButtonNavbarItem<K>[]
  value: K
  onChange: (key: K) => void
  size?: ButtonSize
  className?: string
}

/** The chosen button: white with a dark text, a purple border and a thick dark bar on its left edge (the reference `ButtonNavigation` of the Acutis conversion). */
const ACTIVE_CLASS = 'rounded-md border-primary-500 border-l-4 border-l-primary-700 bg-surface font-medium text-primary-700 shadow-sm hover:bg-surface dark:border-primary-400 dark:border-l-primary-300 dark:text-primary-100'

/** The buttons that are not chosen: dark filled (primary 700) with white text and a primary 500 border. */
const IDLE_CLASS = 'rounded-md border-primary-500 bg-primary-700 font-medium text-white shadow-sm hover:bg-primary-800 active:bg-primary-900 dark:border-primary-500 dark:bg-primary-800 dark:hover:bg-primary-700'

/**
 * A row of buttons that switches one view or section of a page (Diocese / Parish, Calendar / Grid): the chosen button is a white button with a thick dark bar on its left edge, the
 * others are dark filled buttons with white text, and an optional icon sits at the end of the label in the accent colour (theme and dark mode follow). The row
 * wraps on a narrow screen. It is a group of toggle buttons (`aria-pressed`), so Tab moves between the buttons and Enter or Space chooses one.
 */
export function ButtonNavbar<K extends string>({ id, ariaLabel, items, value, onChange, size, className }: ButtonNavbarProps<K>) {
  return (
    <div id={id} role="group" aria-label={ariaLabel} className={cn('flex flex-wrap items-center gap-2', className)}>
      {items.map((item) => {
        const active = item.key === value
        return (
          <Button
            key={item.key}
            id={item.id}
            size={size ?? 'sm'}
            variant={active ? 'outline' : 'primary'}
            className={active ? ACTIVE_CLASS : IDLE_CLASS}
            endIcon={item.icon ? <span className="inline-flex text-warning-400 [&_svg]:size-3.5">{item.icon}</span> : undefined}
            aria-pressed={active}
            disabled={item.disabled}
            onClick={() => { onChange(item.key) }}
          >
            {item.label}
          </Button>
        )
      })}
    </div>
  )
}
