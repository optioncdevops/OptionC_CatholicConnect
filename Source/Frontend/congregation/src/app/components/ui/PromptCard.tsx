import type { ReactNode } from 'react'
import { IconBadge, type IconBadgeTone } from './IconBadge'

export interface PromptCardProps {
  /** Id of the card (`btnAIPromptFind`). */
  id?: string
  /** The glyph on the tinted tile (`<Icon as={Search} size="md" />`). */
  icon: ReactNode
  /** The tint of the tile. */
  tone?: IconBadgeTone
  title: string
  /** One or two short lines under the title; longer text is cut after two lines. */
  description: string
  disabled?: boolean
  onClick: () => void
}

/** A suggestion card: a rounded button with a tinted icon tile, a bold title and a two-line description. The whole card is the button. */
export function PromptCard({ id, icon, tone = 'primary', title, description, disabled, onClick }: PromptCardProps) {
  return (
    <button
      id={id}
      type="button"
      disabled={disabled}
      onClick={onClick}
      className="flex min-w-0 items-start gap-3 rounded-xl border border-line bg-surface p-3 text-left shadow-card transition-colors hover:border-primary-300 hover:bg-primary-50/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-surface-raised dark:hover:border-primary-700 dark:hover:bg-primary-950/40"
    >
      <IconBadge icon={icon} tone={tone} size="md" />
      <span className="min-w-0">
        <span className="block text-sm font-semibold text-fg">{title}</span>
        <span className="mt-0.5 line-clamp-2 block text-xs text-fg-muted">{description}</span>
      </span>
    </button>
  )
}
