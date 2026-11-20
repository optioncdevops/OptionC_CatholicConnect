import type { ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, EmptyState, PrimaryCard, SecondaryCard } from '@app/components/ui'

/** One line of a 360 View list: the main text, a second line, an optional badge and the page that opens the entry. */
export interface Parish360ListItem {
  id: string
  primary: string
  secondary?: string
  badge?: ReactNode
  /** The page View opens with `state: { id }` (no View button when absent). */
  openPath?: string
  /** The id the opened page reads from `location.state`. */
  openId?: number
}

interface Parish360ListCardProps {
  /**
   * Purpose of the card in PascalCase (`Parish360Clergy`); every id is built from it (F-20): the card `cardParish360Clergy`, View All
   * `btnParish360ClergyViewAll`, a line `rowParish360Clergy12` and its View button `btnParish360ClergyView12`.
   */
  name: string
  title: string
  items: readonly Parish360ListItem[]
  emptyTitle: string
  /** The page View All opens; no button when the menu does not show that page. */
  viewAllPath?: string
  /** `secondary` when the card is shown inside another card (F-28). */
  level?: 'primary' | 'secondary'
}

/** A section of the Parish 360 View: a titled card with a short list, View on each line and View All. */
export function Parish360ListCard({ name, title, items, emptyTitle, viewAllPath, level = 'primary' }: Parish360ListCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const Card = level === 'primary' ? PrimaryCard : SecondaryCard
  const actions = viewAllPath === undefined ? undefined : (
    <Button id={`btn${name}ViewAll`} variant="ghost" size="sm" onClick={() => { void navigate(viewAllPath) }}>View All</Button>
  )
  return (
    <Card id={`card${name}`} title={title} actions={actions}>
      {items.length === 0 ? (
        <EmptyState title={emptyTitle} />
      ) : (
        <Stack gap={3}>
          {items.map((item) => (
            <Row key={item.id} id={`row${name}${item.id}`} justify="between" gap={3}>
              <Stack gap={0}>
                <Text weight="medium">{item.primary}</Text>
                {item.secondary && <Text size="xs" tone="muted">{item.secondary}</Text>}
              </Stack>
              <Row gap={2}>
                {item.badge && <Badge tone="primary">{item.badge}</Badge>}
                {item.openPath && (
                  <Button id={`btn${name}View${item.id}`} variant="ghost" size="sm" onClick={() => { void navigate(item.openPath ?? '', { state: { id: item.openId } }) }}>View</Button>
                )}
              </Row>
            </Row>
          ))}
        </Stack>
      )}
    </Card>
  )
  //#endregion
}
