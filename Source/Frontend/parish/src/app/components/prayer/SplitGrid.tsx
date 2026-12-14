import type { ReactNode } from 'react'

export interface SplitGridProps {
  /** The wide column (about 60 %). */
  main: ReactNode
  /** The narrow column (about 40 %); its cards stack with the page gap. */
  side: ReactNode
}

/** Two columns, a wide one and a narrow one (1.5 : 1), that stack on a narrow screen: the layout of the prayer wall, the rosary, the readings and the livestream. */
export function SplitGrid({ main, side }: SplitGridProps) {
  return (
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
      <div className="flex min-w-0 flex-col gap-4">{main}</div>
      <div className="flex min-w-0 flex-col gap-4">{side}</div>
    </div>
  )
}
