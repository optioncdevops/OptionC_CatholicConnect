import type { ReactNode } from 'react'

export interface PrayerHeroProps {
  /** Id of the hero (`heroToday`). */
  id?: string
  /** The small line above the title (`Spiritual resources for today`). */
  eyebrow: string
  title: string
  /** The scripture quote of the day and where it is from. */
  quote?: string
  quoteSource?: string
  /** The line under the quote (the kind of day, the Mass times). */
  details?: string
  /** The buttons under the details. */
  actions?: ReactNode
  /** The panel beside the text (a `CandlePanel`); on a narrow screen it moves above the text. */
  aside?: ReactNode
}

/** The Today hero of the Prayer & Faith Life page: a white card (the surface of a `PortalCard`, on the tinted panel body) split in two, the feast with its quote on the left and a panel (the votive candle) on the right. */
export function PrayerHero({ id, eyebrow, title, quote, quoteSource, details, actions, aside }: PrayerHeroProps) {
  return (
    <section id={id} className="grid overflow-hidden rounded-2xl border border-line bg-surface shadow-[0_1px_2px_rgb(16_24_40/0.04)] dark:bg-surface-raised lg:grid-cols-[minmax(0,1.2fr)_minmax(0,1fr)]">
      <div className="flex flex-col gap-3 px-6 py-6">
        <small className="text-sm text-fg-muted">{eyebrow}</small>
        <h2 className="font-heading text-[clamp(1.625rem,3.2vw,2.125rem)] leading-[1.15] font-semibold text-balance text-fg">{title}</h2>
        {quote ? (
          <blockquote className="my-1 border-l-[3px] border-[#d4a017] pl-3.5 font-heading text-lg leading-relaxed text-fg italic">
            {quote}
            {quoteSource ? <cite className="mt-1 block font-sans text-[0.8125rem] text-fg-muted not-italic">{quoteSource}</cite> : null}
          </blockquote>
        ) : null}
        {details ? <p className="text-sm text-fg-muted">{details}</p> : null}
        {actions ? <div className="flex flex-wrap gap-2.5">{actions}</div> : null}
      </div>
      {aside ? <div className="max-lg:order-first">{aside}</div> : null}
    </section>
  )
}
