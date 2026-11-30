import { Info } from '@app/components/icons/fontAwesome'
import { Icon } from './Icon'
import { Tooltip, type TooltipSide } from './Tooltip'

export interface InfoTipProps {
  /** The explanation, shown in a tooltip when the pointer rests on the icon or the icon has keyboard focus. */
  text: string
  /** Where the tip opens; to the right by default, so a tall tip never covers the icon the pointer is on. */
  side?: TooltipSide
}

/** A small info icon that carries an explanation in a tooltip, for a note that should not take room on the page (the text that used to sit under a switch). */
export function InfoTip({ text, side = 'right' }: InfoTipProps) {
  return (
    <Tooltip content={text} side={side} className="max-w-64 whitespace-normal font-normal">
      <button type="button" aria-label={text} className="inline-flex size-5 shrink-0 items-center justify-center rounded-full text-fg-subtle transition-colors hover:text-primary-600 focus-visible:ring-2 focus-visible:ring-ring/80 focus-visible:outline-none dark:hover:text-primary-300">
        <Icon as={Info} size="sm" />
      </button>
    </Tooltip>
  )
}
