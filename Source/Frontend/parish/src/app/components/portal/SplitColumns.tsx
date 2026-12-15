import type { ReactNode } from 'react'

/** Two independently flowing columns, about 60 : 40 from a laptop up (one column on a phone and a tablet): each child is as tall as its own content and the columns align to the top (or `center`), so a short card never stretches or leaves a gap beside a tall one. */
export function SplitColumns({ id, left, right, center }: { id?: string; left: ReactNode; right?: ReactNode; center?: boolean }) {
  return (
    <div id={id} className={right ? `grid grid-cols-1 ${center ? 'items-center' : 'items-start'} gap-4 lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)]` : 'grid grid-cols-1 gap-4'}>
      <div className="flex min-w-0 flex-col gap-4">{left}</div>
      {right ? <div className="flex min-w-0 flex-col gap-4">{right}</div> : null}
    </div>
  )
}
