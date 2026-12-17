import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'

export interface TextActionProps {
  id?: string
  children: string
  onClick: () => void
  /** What a screen reader hears when the visible text alone is ambiguous. */
  description?: string
  /** `expanded` state of a control that opens or closes content in place. */
  expanded?: boolean
  /** The id of the content a control opens or closes in place. */
  controls?: string
}

/**
 * The in-page text action (Read More, Read Full Gospel, Read Full Prayer, Read Message): a button drawn exactly like `CardLink` with `primary` (brand colour, semibold, arrow, a 36 px hit area, underlined on hover, a focus ring),
 * so a button that opens a dialog and a link that opens a page look the same.
 */
export function TextAction({ id, children, onClick, description, expanded, controls }: TextActionProps) {
  return (
    <button id={id} type="button" onClick={onClick} aria-label={description} aria-expanded={expanded} aria-controls={controls} className="inline-flex min-h-9 items-center gap-1.5 self-start rounded-sm text-sm font-semibold text-primary-700 underline-offset-4 hover:text-primary-800 hover:underline focus-visible:ring-2 focus-visible:ring-primary-500/50 focus-visible:outline-none dark:text-primary-300 dark:hover:text-primary-200">
      {children}
      <Icon as={ArrowRight} size="sm" />
    </button>
  )
}
