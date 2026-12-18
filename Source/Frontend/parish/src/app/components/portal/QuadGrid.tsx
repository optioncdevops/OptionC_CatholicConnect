import type { ReactNode } from 'react'

export interface QuadGridProps {
  id?: string
  topLeft: ReactNode
  bottomLeft?: ReactNode
  topRight?: ReactNode
  bottomRight?: ReactNode
  /** From a laptop up the bottom right card takes the height of the bottom left one and its content scrolls inside it (give that card `scroll`), so a long text on the right never stretches the row. */
  clipBottomRight?: boolean
}

/**
 * Four cards in two columns of about 60 : 40 from a laptop up, laid out as rows: the two cards of a row are the same height (each stretches to the taller of the pair), so the cards line up edge to edge instead of leaving a ragged gap under the
 * shorter column. On a phone and a tablet they stack in reading order (the left column first, then the right). Every cell is a flex box so a card inside it fills the cell.
 */
export function QuadGrid({ id, topLeft, bottomLeft, topRight, bottomRight, clipBottomRight }: QuadGridProps) {
  const cell = 'flex min-w-0'
  return (
    <div id={id} className="grid grid-cols-1 gap-4 [grid-template-areas:'tl''bl''tr''br'] lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] lg:[grid-template-areas:'tl_tr''bl_br']">
      <div className={`${cell} [grid-area:tl]`}>{topLeft}</div>
      {bottomLeft ? <div className={`${cell} [grid-area:bl]`}>{bottomLeft}</div> : null}
      {topRight ? <div className={`${cell} [grid-area:tr]`}>{topRight}</div> : null}
      {bottomRight ? <div className={`${cell} [grid-area:br]${clipBottomRight ? ' lg:relative lg:*:absolute lg:*:inset-0' : ''}`}>{bottomRight}</div> : null}
    </div>
  )
}
