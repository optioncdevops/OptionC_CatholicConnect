import type { ReactNode } from 'react'
import { Text } from '@app/components/layout'
import { CardCell, CardLink, KpiCard, type CardSpan, type KpiTone } from '@app/components/workspace'

export interface DashboardKpiProps {
  /** Id of the card (`cardFundsRaised`). */
  id: string
  label: string
  /** The figure as text. */
  value: string
  /** The period the figure covers (`Year To Date`, `Overall`). */
  hint?: string
  /** A second figure of the same card (`Overall` and its amount), written after the hint. */
  fact?: { label: string; value: string }
  /** The page the card opens: a View All link at the end of the card. */
  to?: string
  /** The figure is zero or unknown: it is drawn quiet. */
  zero?: boolean
  icon: ReactNode
  span?: CardSpan
  /** The soft colour of the card, chosen for what the figure means (money in: success; people and events: primary; a ratio: info; something time-bound: warning). */
  tone?: KpiTone
}

/** One headline count as a card of the card grid (the Diocese count-card pattern): the label, the figure and one icon, the period and the second figure on the left of the bottom line, View All on the right. */
export function DashboardKpi({ id, label, value, hint, fact, to, zero, icon, span = '4', tone }: DashboardKpiProps) {
  //#region Render
  const note = [hint ?? '', fact ? `${fact.label}: ${fact.value}` : ''].filter((part) => part !== '').join(' · ')
  return (
    <CardCell span={span} stretch>
      <KpiCard
        id={id}
        label={label}
        value={value}
        zero={zero}
        icon={icon}
        tone={tone}
        actions={note === '' && !to ? undefined : (
          <>
            <Text tone="muted" size="sm">{note}</Text>
            {to ? <CardLink id={`lnkViewAll${id.replace(/^card|^lnk/, '')}`} to={to} arrow outline description={`View all ${label.toLowerCase()}`}>View All</CardLink> : null}
          </>
        )}
      />
    </CardCell>
  )
  //#endregion
}
