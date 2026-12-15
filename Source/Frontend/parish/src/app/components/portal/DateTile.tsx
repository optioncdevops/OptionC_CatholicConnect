/** A compact calendar-style date block: the month (three letters) above the day number, on a soft theme tile. */
export function DateTile({ month, day }: { month: string; day: string }) {
  return (
    <span className="flex size-12 shrink-0 flex-col items-center justify-center rounded-xl bg-primary-50 text-primary-700 dark:bg-primary-500/15 dark:text-primary-200" aria-hidden>
      <span className="text-[0.6875rem] leading-3 font-semibold tracking-wide uppercase">{month}</span>
      <span className="text-lg leading-6 font-bold">{day}</span>
    </span>
  )
}
