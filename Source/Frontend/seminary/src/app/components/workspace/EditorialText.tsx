import type { ReactNode } from 'react'

/** Editorial text: the app font at a reading size, for a message written by a person (the Bishop's message). Plain text only; the caller never passes markup. */
export function EditorialText({ id, children }: { id?: string; children: ReactNode }) {
  return <blockquote id={id} className="text-base leading-7 text-fg">{children}</blockquote>
}