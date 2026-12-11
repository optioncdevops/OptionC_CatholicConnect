import type { ReactNode } from 'react'
import { Text } from '@app/components/layout'

/**
 * A subsection inside a panel (the lighter, neutral step under a `Card` with `header="band"`): its one title on a neutral band (the muted surface) that spans the subsection's full width with a thin bottom line, then the
 * content. The title keeps the application's own text style (the same size, weight and colour as before); only the band, the line and the compact padding are added. No outer border, no accent line, no icon.
 */
export function SubSection({ id, title, actions, children }: { id?: string; title: string; /** Right end of the title row: an existing View All or calendar link. */ actions?: ReactNode; children?: ReactNode }) {
  return (
    <section id={id} aria-label={title} className="flex min-w-0 flex-col gap-2.5">
      <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 rounded-md border-b border-line-strong/50 bg-surface-muted px-3 py-2">
        <Text weight="semibold">{title}</Text>
        {actions}
      </div>
      {children}
    </section>
  )
}
