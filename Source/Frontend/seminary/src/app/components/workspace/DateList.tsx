export interface DateListItem {
  key: string
  /** Id of the title (`txtDashboardAnnouncementTitle12`) when a test needs it. */
  id?: string
  /** The month and the day shown on the tile ("Nov", "26"), already formatted. */
  month: string
  day: string
  title: string
  detail: string
  /** An optional third line (the start of an announcement), cut to two lines. */
  note?: string
}

/** A short dated list: a neutral date tile, a title and one detail line per row. The tile is decorative; the date is read out as part of the detail for a screen reader. */
export function DateList({ items }: { items: DateListItem[] }) {
  return (
    <ul>
      {items.map((item) => (
        <li key={item.key} className="grid grid-cols-[2.75rem_1fr] items-center gap-3 border-t border-line py-2.5 first:border-t-0 first:pt-0">
          <span className="flex h-12 flex-col items-center justify-center rounded-lg bg-surface-muted leading-none text-fg-muted" aria-hidden>
            <span className="text-[11px] font-semibold tracking-wider uppercase">{item.month}</span>
            <span className="mt-0.5 font-sans text-lg font-semibold text-fg">{item.day}</span>
          </span>
          <span className="min-w-0">
            <span id={item.id} className="block text-base font-medium text-fg">{item.title}</span>
            <span className="block text-sm text-fg-muted"><span className="sr-only">{`${item.month} ${item.day}. `}</span>{item.detail}</span>
            {item.note ? <span className="mt-0.5 line-clamp-2 block text-sm text-fg-muted">{item.note}</span> : null}
          </span>
        </li>
      ))}
    </ul>
  )
}