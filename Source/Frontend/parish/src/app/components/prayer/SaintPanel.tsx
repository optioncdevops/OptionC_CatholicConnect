export interface SaintPanelProps {
  /** The small heading (`Saint Of The Day`). */
  heading: string
  /** The saint's name. */
  name: string
  /** The title or rank of the celebration (`Memorial`). */
  rank?: string
  /** A short life of the saint. */
  summary?: string
  /** The label before the patronage (`Patron of`) and what the saint is patron of. */
  patronLabel?: string
  patronage?: string
}

/** A plain panel with the saint of the day: the right half of the Today hero. */
export function SaintPanel({ heading, name, rank, summary, patronLabel, patronage }: SaintPanelProps) {
  return (
    <div className="flex h-full min-h-[17.5rem] flex-col justify-center gap-2 border-line px-6 py-6 lg:border-l max-lg:min-h-0">
      <small className="text-xs font-semibold tracking-wide text-fg-muted uppercase">{heading}</small>
      <h3 className="font-heading text-2xl leading-tight font-semibold text-fg">{name}</h3>
      {rank ? <span className="w-fit rounded-full border border-[#d4a017] px-2.5 py-0.5 text-xs text-fg">{rank}</span> : null}
      {summary ? <p className="text-sm leading-relaxed text-fg-muted">{summary}</p> : null}
      {patronage ? <p className="text-sm text-fg-muted"><b className="font-semibold text-fg">{patronLabel} </b>{patronage}</p> : null}
    </div>
  )
}
