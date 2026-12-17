import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import { TextAction } from './TextAction'

/** The height a folded box shows; keep it equal to the `max-h` class below. */
const FOLDED_HEIGHT_PX = 320

export interface ExpandableBoxProps {
  /** Id of the box (`areaDashboardSaint`); its button is `{id}ReadMore`. */
  id: string
  /** What the content is, for the name a screen reader hears ("Saint of the Day"). */
  label: string
  children: ReactNode
}

/**
 * Keeps long content from stretching a card: content taller than 320 px is cut there with a soft fade and a Read More button, which opens it in place (Show Less folds it again). Shorter content shows as it is, with no button.
 * The height is measured while the content changes, so it also fits content that arrives later, such as a widget's.
 */
export function ExpandableBox({ id, label, children }: ExpandableBoxProps) {
  const contentRef = useRef<HTMLDivElement>(null)
  const boxId = useId()
  const [long, setLong] = useState(false)
  const [open, setOpen] = useState(false)

  useEffect(() => {
    const content = contentRef.current
    if (!content) return
    const observer = new ResizeObserver(() => { setLong(content.offsetHeight > FOLDED_HEIGHT_PX) })
    observer.observe(content)
    return () => { observer.disconnect() }
  }, [])

  const folded = long && !open
  return (
    <div id={id} className="flex min-w-0 flex-col gap-2">
      <div id={boxId} className={cn('min-w-0', !open && 'max-h-[320px] overflow-hidden', folded && '[mask-image:linear-gradient(to_bottom,black_80%,transparent)]')}>
        <div ref={contentRef} className="flow-root">{children}</div>
      </div>
      {long && <TextAction id={`${id}ReadMore`} expanded={open} controls={boxId} description={open ? `Show less of ${label}` : `Read more of ${label}`} onClick={() => { setOpen((value) => !value) }}>{open ? 'Show Less' : 'Read More'}</TextAction>}
    </div>
  )
}
