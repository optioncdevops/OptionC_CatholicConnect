import type { ReactNode } from 'react'

export interface CenterIntroProps {
  /** A mark above the title (an `IconBadge`). */
  icon?: ReactNode
  /** The big line (a greeting). */
  title: string
  /** The line under it, in the brand colour. */
  subtitle?: string
  /** A short line of body text. */
  description?: string
}

/** A centred welcome block: a mark, a large title, a coloured line under it and a short text. */
export function CenterIntro({ icon, title, subtitle, description }: CenterIntroProps) {
  return (
    <div className="flex flex-col items-center gap-1.5 px-2 py-4 text-center">
      {icon ? <div className="mb-2">{icon}</div> : null}
      <h3 className="font-heading text-3xl leading-9 font-bold tracking-tight text-fg [overflow-wrap:anywhere]">{title}</h3>
      {subtitle ? <p className="text-lg font-semibold text-primary-600 dark:text-primary-300">{subtitle}</p> : null}
      {description ? <p className="mt-1 max-w-sm text-sm text-fg-muted">{description}</p> : null}
    </div>
  )
}
