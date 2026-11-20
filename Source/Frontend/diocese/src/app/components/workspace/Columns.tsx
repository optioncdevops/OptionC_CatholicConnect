import type { ReactNode } from 'react'

export interface ColumnsProps {
  children?: ReactNode
}

/** Three sections side by side (stacked on a phone) split by thin vertical hairlines instead of boxes of their own. */
export function Columns({ children }: ColumnsProps) {
  return <div className="grid gap-6 md:grid-cols-3 md:gap-0 md:divide-x md:divide-line [&>*]:md:px-6 [&>*:first-child]:md:pl-0 [&>*:last-child]:md:pr-0">{children}</div>
}
