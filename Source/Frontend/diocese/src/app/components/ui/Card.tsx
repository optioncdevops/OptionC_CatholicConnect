import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface CardProps {
  title?: ReactNode
  description?: ReactNode
  /** Right side of the header: buttons, a badge, a menu. */
  actions?: ReactNode
  footer?: ReactNode
  /** Remove the body padding (a table or a list fills the card). */
  flush?: boolean
  children?: ReactNode
  className?: string
}

export function Card({ title, description, actions, footer, flush, children, className }: CardProps) {
  const hasHeader = title || description || actions
  return (
    <section className={cn('rounded-2xl border border-line bg-surface shadow-card dark:bg-surface-raised', className)}>
      {hasHeader && (
        <header className="flex items-start justify-between gap-3 border-b border-line px-5 py-3.5">
          <div className="min-w-0">
            {title && <h2 className="text-base font-semibold text-fg">{title}</h2>}
            {description && <p className="mt-0.5 text-sm text-fg-muted">{description}</p>}
          </div>
          {actions && <div className="flex shrink-0 items-center gap-2">{actions}</div>}
        </header>
      )}
      <div className={cn(!flush && 'px-5 py-4')}>{children}</div>
      {footer && <footer className="border-t border-line px-5 py-3">{footer}</footer>}
    </section>
  )
}
