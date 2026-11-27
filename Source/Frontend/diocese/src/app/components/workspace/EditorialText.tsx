import type { ReactNode } from 'react'

/** Editorial text: the serif face of the brand at a reading size, for a message written by a person (the Bishop's message). Plain text only; the caller never passes markup. */
export function EditorialText({ id, children }: { id?: string; children: ReactNode }) {
  return <blockquote id={id} className="font-serif text-[1.1875rem] leading-[1.7] text-fg">{children}</blockquote>
}