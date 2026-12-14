import type { ReactNode } from 'react'
import { Text } from '@app/components/layout'
import { CardCell, CardLink, KpiCard, type CardSpan, type KpiTone } from '@app/components/workspace'

export interface DashboardTileProps {
  /** Id of the card (`cardOpenJobs`); its link is `lnk{name}`. */
  id: string
  label: string
  /** The figure as text. */
  value: string
  /** The figure is zero: it is drawn quiet. */
  zero?: boolean
  /** A short note on the left of the bottom line ("Last 30 Days"). */
  hint?: string
  /** The page the tile opens (every tile links to its page). */
  to: string
  /** The words of the link (View All by default). */
  linkText?: string
  /** Router state passed to the page the link opens. */
  state?: unknown
  icon: ReactNode
  /** The soft colour of the card, by what it counts (success: open, info: scheduled or sent, warning: needs attention, primary: totals). */
  tone?: KpiTone
  span?: CardSpan
}

/** One count of the dashboard as a card of the card grid: the label, the figure and one icon, the note on the left of the bottom line and the link to its page on the right. */
export function DashboardTile({ id, label, value, zero, hint, to, linkText = 'View All', state, icon, tone, span = '3' }: DashboardTileProps) {
  //#region Render
  return (
    <CardCell span={span} stretch>
      <KpiCard
        id={id}
        label={label}
        value={value}
        zero={zero}
        icon={icon}
        tone={tone}
        actions={(
          <>
            <Text tone="muted" size="sm">{hint ?? ''}</Text>
            <CardLink id={`lnk${id.replace(/^card/, '')}`} to={to} state={state} arrow outline description={`${linkText}: ${label}`}>{linkText}</CardLink>
          </>
        )}
      />
    </CardCell>
  )
  //#endregion
}
