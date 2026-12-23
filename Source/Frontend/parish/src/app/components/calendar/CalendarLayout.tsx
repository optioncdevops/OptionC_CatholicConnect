import type { ReactNode } from 'react'

/** A calendar page: the calendar on the left and a narrow rail (the selected day, what is next, the filters) on the right; one column below a wide screen. */
export function CalendarLayout({ main, aside }: { main: ReactNode; aside: ReactNode }) {
  return (
    <div className="grid grid-cols-1 items-start gap-4 xl:grid-cols-[minmax(0,1fr)_20rem]">
      <div className="min-w-0">{main}</div>
      <aside className="grid min-w-0 gap-4 md:grid-cols-2 xl:grid-cols-1">{aside}</aside>
    </div>
  )
}
