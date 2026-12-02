import type { ReactNode } from 'react'

export interface HeroBannerProps {
  /** Id of the banner (`cardEventHero`). */
  id?: string
  /** The big headline. */
  title: string
  /** The line under the headline (a date, a place). */
  subtitle?: ReactNode
  /** A logo shown at the very top of the banner, above the badge (a small image element). */
  logo?: ReactNode
  /** Small items shown above the headline (a status badge). */
  badge?: ReactNode
  /** A picture that fills the banner behind the colour (an image element with `object-cover`); without one the banner is the colour alone. */
  media?: ReactNode
  /** Content under the subtitle (a countdown). */
  children?: ReactNode
}

/**
 * A wide banner for the top of a public page: a deep brand colour over an optional picture, with the title large in white. It reads the same in the
 * light and the dark theme (the text is always white on the colour), and the picture never lowers the contrast because the colour covers it.
 */
export function HeroBanner({ id, title, subtitle, logo, badge, media, children }: HeroBannerProps) {
  return (
    <section id={id} className="relative isolate overflow-hidden rounded-2xl bg-primary-800 text-white shadow-card">
      {media && <div className="absolute inset-0 -z-20 [&_img]:size-full [&_img]:object-cover" aria-hidden>{media}</div>}
      <div className="absolute inset-0 -z-10 bg-gradient-to-br from-primary-900/95 via-primary-800/90 to-primary-600/80" aria-hidden />
      <div className="flex flex-col gap-4 px-5 py-8 sm:px-10 sm:py-12">
        {logo && <div>{logo}</div>}
        {badge && <div className="flex flex-wrap items-center gap-2">{badge}</div>}
        <h1 className="max-w-3xl text-3xl font-semibold tracking-tight text-balance sm:text-5xl">{title}</h1>
        {subtitle && <p className="max-w-3xl text-base text-white/90 sm:text-lg">{subtitle}</p>}
        {children && <div className="mt-2">{children}</div>}
      </div>
    </section>
  )
}

export interface HeroStatProps {
  /** Id of the value (`txtCountdownDay`). */
  id?: string
  value: string
  label: string
}

/** One figure on a hero banner (a countdown unit): the value large, its label small, on a see-through tile. */
export function HeroStat({ id, value, label }: HeroStatProps) {
  return (
    <div className="min-w-18 rounded-xl bg-white/15 px-4 py-3 text-center ring-1 ring-white/25 backdrop-blur-sm">
      <p id={id} className="text-2xl font-semibold tabular-nums sm:text-3xl">{value}</p>
      <p className="text-xs text-white/85">{label}</p>
    </div>
  )
}

/** A short statement on a hero banner (the event has started or ended), in white. */
export function HeroNote({ id, children }: { id?: string; children: ReactNode }) {
  return <p id={id} className="text-lg font-semibold text-white">{children}</p>
}
