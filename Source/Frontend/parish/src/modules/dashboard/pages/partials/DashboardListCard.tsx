import { Text } from '@app/components/layout'
import { Card, CardCell, CardLink, RowList, type RowListItem } from '@app/components/workspace'

interface DashboardListCardProps {
  /** Id of the card (`cardDashboardAnnouncements`); the lines get the id with the item id. */
  id: string
  title: string
  items: readonly RowListItem[]
  /** The sentence shown when the list is empty. */
  emptyText: string
  /** The page View All opens. */
  viewAllPath: string
}

/** A section of the dashboard: a card with a short list, one hairline between lines, and View All in the header (legacy widgets 7 to 12). Cards of one row have the same height. */
export function DashboardListCard({ id, title, items, emptyText, viewAllPath }: DashboardListCardProps) {
  //#region Render
  return (
    <CardCell span="6" stretch>
      <Card id={id} title={title} actions={<CardLink id={`lnk${id}ViewAll`} to={viewAllPath} arrow description={`View all ${title.toLowerCase()}`}>View All</CardLink>}>
        {items.length === 0 ? (
          <Text tone="muted" size="md">{emptyText}</Text>
        ) : (
          <RowList id={id} items={items} />
        )}
      </Card>
    </CardCell>
  )
  //#endregion
}