import { Cake } from 'lucide-react'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, EmptyState, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardBirthday } from '../../types/Dashboard.types'
import { birthdayDetail } from '../../utils/dashboardUtils'

export interface DashboardBirthdaysCardProps {
  birthdays: DashboardBirthday[]
}

/** The upcoming birthdays (the legacy "Wishes" card): the next birthdays within the coming 30 days, each with the date and the age reached. */
export function DashboardBirthdaysCard({ birthdays }: DashboardBirthdaysCardProps) {
  //#region Render
  return (
    <PrimaryCard title="Birthdays">
      {birthdays.length === 0 ? (
        <EmptyState icon={<Icon as={Cake} size="lg" />} title="No Upcoming Birthdays" description="No birthday falls in the next 30 days." />
      ) : (
        <Stack gap={3}>
          {birthdays.map((birthday) => (
            <Row key={`${birthday.name}-${birthday.nextBirthday}`} justify="between" gap={3}>
              <Stack gap={0}>
                <Text weight="semibold">{birthday.name}</Text>
                <Text size="xs" tone="muted">{birthdayDetail(birthday)}</Text>
              </Stack>
              <Badge tone="primary">{formatDate(birthday.nextBirthday)}</Badge>
            </Row>
          ))}
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
