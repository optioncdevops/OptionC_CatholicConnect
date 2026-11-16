import { Award } from 'lucide-react'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, EmptyState, Icon } from '@app/components/ui'
import type { DashboardJubilee } from '../../types/Dashboard.types'
import { jubileeBadge, jubileeDetail } from '../../utils/dashboardUtils'

export interface DashboardJubileesCardProps {
  jubilees: DashboardJubilee[]
}

/** The ordination jubilees of the year: the pastors who reach 25 (Silver), 40 (Ruby) or 50 (Golden) years since their ordination this calendar year. */
export function DashboardJubileesCard({ jubilees }: DashboardJubileesCardProps) {
  //#region Render
  return (
    <PrimaryCard title="Jubilees This Year">
      {jubilees.length === 0 ? (
        <EmptyState icon={<Icon as={Award} size="lg" />} title="No Jubilees This Year" description="No pastor reaches 25, 40 or 50 years of ordination this year." />
      ) : (
        <Stack gap={3}>
          {jubilees.map((jubilee) => (
            <Row key={`${jubilee.name}-${jubilee.anniversaryDate}`} justify="between" gap={3}>
              <Stack gap={0}>
                <Text weight="semibold">{jubilee.name}</Text>
                <Text size="xs" tone="muted">{jubileeDetail(jubilee)}</Text>
              </Stack>
              <Badge tone="gold">{jubileeBadge(jubilee)}</Badge>
            </Row>
          ))}
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
