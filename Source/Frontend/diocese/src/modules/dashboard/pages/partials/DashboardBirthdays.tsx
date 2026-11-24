import { Cake } from '@app/components/icons/fontAwesome'
import { Text } from '@app/components/layout'
import { Badge, Icon } from '@app/components/ui'
import { Card, CardCell, DateList } from '@app/components/workspace'
import type { DashboardDateRow } from '../../types/Dashboard.types'

export interface DashboardBirthdaysProps {
  rows: DashboardDateRow[]
  /** The role may see people records (otherwise the empty line says it does not include them). */
  canSeePeople: boolean
}

/** Birthdays: the celebrants of the next 30 days with their date, on a card with a faint celebration pattern. */
export function DashboardBirthdays({ rows, canSeePeople }: DashboardBirthdaysProps) {
  //#region Render
  return (
    <CardCell span="4" stretch>
      <Card id="crdDashboardBirthdays" title="Birthdays" icon={<Icon as={Cake} size="md" />} actions={<Badge tone="neutral">{String(rows.length)}</Badge>}>
        {rows.length === 0 ? <Text tone="muted" size="md">{canSeePeople ? 'No upcoming birthdays in the next 30 days.' : 'Your role does not include people records.'}</Text> : <DateList items={rows} />}
      </Card>
    </CardCell>
  )
  //#endregion
}