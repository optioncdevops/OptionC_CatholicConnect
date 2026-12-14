import { ArrowRight, CircleCheck, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface ChoiceCardProps {
  /** Id of the card's button (`btnRegisterAsFamily`). */
  id: string
  icon: AppIconComponent
  title: string
  description: string
  /** Short lines of what the choice includes, each with a check mark. */
  points?: readonly string[]
  /** The call to action at the foot of the card ("Start Family Registration"). */
  actionLabel: string
  /** The leading choice of a set: a filled icon tile. */
  featured?: boolean
  onClick: () => void
}

/**
 * A large clickable card for one choice on a public page (one of a few ways to go on): an icon tile, the title, a description, optional check-marked points
 * and the call to action with an arrow. The whole card is one button; it lifts and takes the accent border on hover and shows the focus ring from the keyboard.
 */
export function ChoiceCard({ id, icon: Glyph, title, description, points, actionLabel, featured = false, onClick }: ChoiceCardProps) {
  return (
    <button
      id={id}
      type="button"
      onClick={onClick}
      className="group flex h-full w-full flex-col items-start gap-4 rounded-2xl border border-line bg-surface p-6 text-left shadow-card transition duration-150 hover:-translate-y-0.5 hover:border-primary-400 hover:shadow-lg focus-visible:ring-2 focus-visible:ring-ring/80 focus-visible:ring-offset-2 focus-visible:ring-offset-page focus-visible:outline-none sm:p-8 dark:bg-surface-raised dark:hover:border-primary-500"
    >
      <span className={cn('flex size-14 shrink-0 items-center justify-center rounded-2xl text-2xl', featured ? 'bg-primary-600 text-white' : 'bg-primary-50 text-primary-700 dark:bg-primary-950 dark:text-primary-200')} aria-hidden>
        <Glyph />
      </span>
      <span className="flex flex-col gap-2">
        <span className="font-heading text-xl font-bold tracking-tight text-fg sm:text-2xl">{title}</span>
        <span className="text-sm text-fg-muted sm:text-base">{description}</span>
      </span>
      {points && points.length > 0 && (
        <span className="flex flex-col gap-2">
          {points.map((point) => (
            <span key={point} className="flex items-start gap-2.5 text-sm text-fg">
              <CircleCheck className="mt-0.5 size-4 shrink-0 text-primary-600 dark:text-primary-300" aria-hidden />
              {point}
            </span>
          ))}
        </span>
      )}
      <span className="mt-auto inline-flex items-center gap-2 pt-2 text-sm font-semibold text-primary-700 transition-[gap] duration-150 group-hover:gap-3 dark:text-primary-300">
        {actionLabel}
        <ArrowRight className="size-4" aria-hidden />
      </span>
    </button>
  )
}
