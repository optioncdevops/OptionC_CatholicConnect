import { Quote } from '@app/components/icons/fontAwesome'
import type { ReactNode } from 'react'
import { Icon } from '@app/components/ui'

/**
 * A message written by a person, set on a soft neutral inset with a small muted quotation mark above it and the serif face of the brand at a reading size. Plain text only; the
 * caller never passes markup. The inset is one flat surface (it is not a card).
 */
export function EditorialQuote({ id, children }: { id?: string; children: ReactNode }) {
  return (
    <figure className="rounded-lg bg-surface-muted px-4 py-3.5">
      <span className="mb-1.5 flex text-primary-400 dark:text-primary-300" aria-hidden><Icon as={Quote} size="sm" /></span>
      <blockquote id={id} className="font-serif text-[1.1875rem] leading-[1.65] text-fg">{children}</blockquote>
    </figure>
  )
}