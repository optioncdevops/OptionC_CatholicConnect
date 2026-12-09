import { cn } from '@app/utilities/cn'

/** How a piece of text differs between two versions. */
export type DiffKind = 'same' | 'added' | 'removed'

/** One piece of text of a comparison. */
export interface DiffSegment {
  text: string
  kind: DiffKind
}

export interface DiffTextProps {
  id?: string
  segments: readonly DiffSegment[]
  className?: string
}

/**
 * A paragraph of a comparison: unchanged text as it is, added text on a light green ground, removed text struck through on a light red one. The meaning is also in the
 * markup (`ins` and `del`), so it does not rest on colour alone.
 */
export function DiffText({ id, segments, className }: DiffTextProps) {
  return (
    <p id={id} className={cn('leading-7 text-fg [overflow-wrap:anywhere]', className)}>
      {segments.map((segment, index) => {
        if (segment.kind === 'added') return <ins key={index} className="rounded-sm bg-success-600/15 px-0.5 text-success-700 no-underline dark:text-success-400">{segment.text}</ins>
        if (segment.kind === 'removed') return <del key={index} className="rounded-sm bg-danger-600/15 px-0.5 text-danger-700 line-through dark:text-danger-400">{segment.text}</del>
        return <span key={index}>{segment.text}</span>
      })}
    </p>
  )
}
