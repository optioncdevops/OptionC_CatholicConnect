import type { ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, PrimaryCard, EmptyState } from '@app/components/ui'

/** One line of a dashboard list: the main text, a second line and an optional badge. */
export interface DashboardListItem {
  id: string
  primary: string
  secondary?: string
  badge?: ReactNode
}

interface DashboardListCardProps {
  /** Id of the card (`cardDashboardAnnouncements`); the lines get the id with the item id. */
  id: string
  title: string
  items: readonly DashboardListItem[]
  emptyTitle: string
  /** The page View All opens. */
  viewAllPath: string
}

/** A section of the dashboard: a titled card with a short list and View All (legacy widgets 7 to 12). */
export function DashboardListCard({ id, title, items, emptyTitle, viewAllPath }: DashboardListCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <PrimaryCard title={title} actions={<Button id={`btn${id}ViewAll`} variant="ghost" size="sm" onClick={() => { void navigate(viewAllPath) }}>View All</Button>}>
      {items.length === 0 ? (
        <EmptyState title={emptyTitle} />
      ) : (
        <Stack gap={3}>
          {items.map((item) => (
            <Row key={item.id} id={`${id}${item.id}`} justify="between" gap={3}>
              <Stack gap={0}>
                <Text weight="medium">{item.primary}</Text>
                {item.secondary && <Text size="xs" tone="muted">{item.secondary}</Text>}
              </Stack>
              {item.badge && <Badge tone="primary">{item.badge}</Badge>}
            </Row>
          ))}
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
