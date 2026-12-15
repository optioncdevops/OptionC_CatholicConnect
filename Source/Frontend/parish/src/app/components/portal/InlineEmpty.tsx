import type { ReactNode } from 'react'

/** A compact, friendly empty state set on one line: a small muted icon and one sentence, with no box and almost no padding, so a section without data stays as short as its heading. */
export function InlineEmpty({ id, icon, children }: { id?: string; icon?: ReactNode; children: string }) {
  return (
    <p id={id} className="flex items-center gap-2 text-sm text-fg-muted">
      {icon ? <span className="shrink-0 text-fg-subtle" aria-hidden>{icon}</span> : null}
      {children}
    </p>
  )
}
