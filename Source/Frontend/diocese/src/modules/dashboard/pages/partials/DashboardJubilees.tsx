import { Award } from '@app/components/icons/fontAwesome'
import { Badge, EmptyState, Icon } from '@app/components/ui'
import { Card, CardCell, DateList } from '@app/components/workspace'
import type { DashboardDateRow } from '../../types/Dashboard.types'

export interface DashboardJubileesProps {
  rows: DashboardDateRow[]
  /** The role may see people records (otherwise the empty line says it does not include them). */
  canSeePeople: boolean
}

/** Jubilees This Year: the pastors who reach 25, 40 or 50 years of ordination, with the anniversary date, on a card with a gold edge. */
export function DashboardJubilees({ rows, canSeePeople }: DashboardJubileesProps) {
  //#region Render
  return (
    <CardCell span="4" stretch>
      <Card id="crdDashboardJubilees" title="Jubilees this year" icon={<Icon as={Award} size="md" />} actions={<Badge tone="neutral">{String(rows.length)}</Badge>}>
        {rows.length === 0 ? <EmptyState compact icon={<Icon as={Award} size="md" />} title={canSeePeople ? 'No ordination jubilees this year.' : 'Your role does not include people records.'} /> : <DateList items={rows} />}
      </Card>
    </CardCell>
  )
  //#endregion
}