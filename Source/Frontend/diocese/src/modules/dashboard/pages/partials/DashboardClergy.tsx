import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Row, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { Card, CardCell, CardLink, DonutChart, type DonutSegment, type DonutTone } from '@app/components/workspace'
import type { DashboardAction } from '../../hooks/useDashboardActions'
import type { DashboardClergySegment } from '../../types/Dashboard.types'
import { formatCount } from '../../utils/dashboardUtils'

export interface DashboardClergyProps {
  segments: DashboardClergySegment[]
  /** The create shortcut for a pastor, when the role may use it. */
  addPastor: DashboardAction | undefined
}

const TONES: Record<DashboardClergySegment['key'], DonutTone> = { pastors: 1, religiousMen: 2, religiousWomen: 3, seminarians: 4 }

/**
 * Clergy And Religious as one composition: a donut with the total in the middle and a legend of the four categories beside it (name, count, share), not four cards and
 * four bars. The data is the dashboard's own counts. A category of zero stays listed; with nobody recorded the card says so and offers Add Pastor.
 */
export function DashboardClergy({ segments, addPastor }: DashboardClergyProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const total = segments.reduce((sum, segment) => sum + segment.value, 0)
  const donut: DonutSegment[] = segments.map((segment) => ({
    key: segment.key,
    label: segment.label,
    value: segment.value,
    display: segment.display,
    percentLabel: segment.percentLabel,
    tone: TONES[segment.key],
    to: segment.to,
    id: segment.to ? `lnkStat${segment.key.charAt(0).toUpperCase()}${segment.key.slice(1)}` : undefined,
  }))
  const description = `Clergy and religious, ${String(total)} in total. ${segments.map((segment) => `${segment.label} ${segment.display}, ${segment.percentLabel}`).join('. ')}.`
  return (
    <CardCell span="7" stretch>
      <Card id="crdDashboardClergy" title="Clergy and religious" actions={<CardLink id="lnkClergyPastors" to="/priests" arrow description="View pastors">View Pastors</CardLink>}>
        {total === 0 ? (
          <Row gap={4}>
            <Text tone="muted" size="md">No clergy or religious are recorded yet.</Text>
            {addPastor ? <Button id="btnClergyAddPastor" variant="secondary" startIcon={<Icon as={Plus} size="sm" />} onClick={() => { void navigate(addPastor.to) }}>{addPastor.label}</Button> : null}
          </Row>
        ) : (
          <DonutChart id="chtDashboardClergy" totalDisplay={formatCount(total)} totalLabel="Total" segments={donut} description={description} />
        )}
      </Card>
    </CardCell>
  )
  //#endregion
}