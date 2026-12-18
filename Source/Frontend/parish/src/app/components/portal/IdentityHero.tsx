import type { ReactNode } from 'react'
import { initialsOf } from '@app/utilities/format'

export interface IdentityHeroProps {
  /** Id of the hero (`crdParish360Hero`). */
  id?: string
  /** The organization's name. */
  name: string
  /** The logo or photo as an image source; a quiet monogram of the initials shows when there is none. */
  imageSrc?: string
  /** The small line above the name (the diocese and the deanery). */
  eyebrow?: string
  /** The place line (the address). */
  place?: ReactNode
  /** The icon before the place line. */
  placeIcon?: ReactNode
  /** The one action (View Parish). */
  actions?: ReactNode
  /** Replaces the logo or monogram (a person's photo with its own loading). */
  leading?: ReactNode
  /** A row of small facts under the place line (badges). */
  children?: ReactNode
}

/**
 * The identity card of an overview page, set as a typographic block: a small muted line (the diocese), the name large and tight, the place under it, and the one action at the end. The logo or photo is a modest 64 px rounded square with a hairline
 * border; without one, a neutral monogram of the initials stands in. White surface, no gradient, no badges. On a phone the mark sits above the text and the action below it.
 */
export function IdentityHero({ id, name, imageSrc, eyebrow, place, placeIcon, actions, leading, children }: IdentityHeroProps) {
  return (
    <section id={id} aria-label={name} className="flex min-w-0 flex-col gap-4 rounded-2xl border border-line bg-surface p-5 shadow-[0_1px_2px_rgb(16_24_40/0.04)] sm:flex-row sm:items-center sm:gap-5 sm:p-6 dark:bg-surface-raised">
      {leading ? <span className="shrink-0">{leading}</span> : imageSrc ? (
        <img src={imageSrc} alt={`${name} logo`} className="size-16 shrink-0 rounded-xl border border-line bg-surface object-cover" />
      ) : (
        <span role="img" aria-label={name} className="flex size-16 shrink-0 items-center justify-center rounded-xl border border-line bg-surface-muted font-sans text-xl font-semibold tracking-wide text-fg-muted">{initialsOf(name)}</span>
      )}
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        {eyebrow ? <p className="text-xs font-medium tracking-wide text-fg-muted uppercase">{eyebrow}</p> : null}
        <h2 className="font-sans text-2xl leading-8 font-bold! tracking-tight break-words text-fg sm:text-[1.75rem] sm:leading-9">{name}</h2>
        {place ? <p className="flex items-start gap-2 text-sm text-fg-muted">{placeIcon ? <span className="mt-0.5 shrink-0 text-fg-subtle" aria-hidden>{placeIcon}</span> : null}<span className="min-w-0 break-words">{place}</span></p> : null}
        {children ? <div className="mt-1 flex flex-wrap items-center gap-2">{children}</div> : null}
      </div>
      {actions ? <div className="shrink-0 self-start sm:self-center">{actions}</div> : null}
    </section>
  )
}
