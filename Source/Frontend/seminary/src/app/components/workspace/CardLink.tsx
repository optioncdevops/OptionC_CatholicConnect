import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Link } from 'react-router-dom'
import { buttonClass, Icon } from '@app/components/ui'

export interface CardLinkProps {
  id?: string
  to: string
  children: string
  /** What a screen reader hears when the visible text alone is ambiguous ("View all parishes"). */
  description?: string
  /** An arrow after the text (a link that leaves the card for a list). */
  arrow?: boolean
  /** The main reading action of a card: semibold instead of medium. */
  primary?: boolean
  /** Draw the link as a small outline button, the same look as the Add button beside it on a KPI card. */
  outline?: boolean
  /** Router state passed to the page the link opens (the id of an entry). */
  state?: unknown
}

/**
 * A link inside a card: brand colour, underlined on hover, a 36 px hit area, an optional arrow and an accessible name that can say more than the visible text. Every card
 * link has the same hover (darker, underlined) and the same keyboard focus (a ring).
 */
export function CardLink({ id, to, children, description, arrow, primary, outline, state }: CardLinkProps) {
  return (
    <Link
      id={id}
      to={to}
      state={state}
      aria-label={description}
      className={outline
        ? buttonClass('outline', 'xs')
        : `inline-flex min-h-9 items-center gap-1.5 rounded-sm text-sm text-primary-700 underline-offset-4 hover:text-primary-800 hover:underline focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none dark:text-primary-300 dark:hover:text-primary-200 ${primary ? 'font-semibold' : 'font-medium'}`}
    >
      {children}
      {arrow ? <Icon as={ArrowRight} size="sm" /> : null}
    </Link>
  )
}