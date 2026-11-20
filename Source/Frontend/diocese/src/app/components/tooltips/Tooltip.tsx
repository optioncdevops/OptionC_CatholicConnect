import type { ReactNode } from 'react'
import { Tooltip as UiTooltip } from '@app/components/ui/Tooltip'

export interface TooltipProps {
  /** The tip: text, or a short element (its text is used). */
  content: ReactNode
  side?: 'top' | 'bottom' | 'right'
  className?: string
  /** Classes of the wrapper around the trigger. */
  triggerClassName?: string
  children: ReactNode
}

/** Plain text of a tip: a string as it is, an element by the text inside it. */
const textOf = (node: ReactNode): string => {
  if (node === null || node === undefined || typeof node === 'boolean') return ''
  if (typeof node === 'string' || typeof node === 'number') return String(node)
  if (Array.isArray(node)) return node.map(textOf).join('')
  if (typeof node === 'object' && 'props' in node) return textOf((node.props as { children?: ReactNode }).children)
  return ''
}

/** The form controls' tooltip: the app's shared `Tooltip` behind the `content` prop the controls use. */
export function Tooltip({ content, side = 'top', children }: TooltipProps) {
  const text = textOf(content)
  return text ? <UiTooltip text={text} side={side}>{children}</UiTooltip> : <>{children}</>
}
