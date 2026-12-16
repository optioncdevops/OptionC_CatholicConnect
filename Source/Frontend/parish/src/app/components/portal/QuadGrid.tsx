import type { ReactNode } from 'react'

export interface QuadGridProps {
  id?: string
  topLeft: ReactNode
  bottomLeft?: ReactNode
  topRight?: ReactNode
  bottomRight?: ReactNode
}

/**
 * Four cards in two columns of about 60 : 40 from a laptop up, laid out as rows: the two cards of a row are the same height (each stretches to the taller of the pair), so the cards line up edge to edge instead of leaving a ragged gap under the
 * shorter column. On a phone and a tablet they stack in reading order (the left column first, then the right). Every cell is a flex box so a card inside it fills the cell.
 */
export function QuadGrid({ id, topLeft, bottomLeft, topRight, bottomRight }: QuadGridProps) {
  const cell = 'flex min-w-0'
  return (
    <div id={id} className="grid grid-cols-1 gap-4 [grid-template-areas:'tl''bl''tr''br'] lg:grid-cols-[minmax(0,3fr)_minmax(0,2fr)] lg:[grid-template-areas:'tl_tr''bl_br']">
      <div className={`${cell} [grid-area:tl]`}>{topLeft}</div>
      {bottomLeft ? <div className={`${cell} [grid-area:bl]`}>{bottomLeft}</div> : null}
      {topRight ? <div className={`${cell} [grid-area:tr]`}>{topRight}</div> : null}
      {bottomRight ? <div className={`${cell} [grid-area:br]`}>{bottomRight}</div> : null}
    </div>
  )
}
