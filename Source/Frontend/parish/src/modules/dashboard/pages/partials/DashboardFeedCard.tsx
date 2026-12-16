import type { ReactNode } from 'react'
import { Alert, Skeleton } from '@app/components/ui'
import { Stack } from '@app/components/layout'
import { InlineEmpty, PortalCard } from '@app/components/portal'
import { CardLink, RowList, type RowListItem } from '@app/components/workspace'
import { errorMessage } from '@app/api/unwrapEnvelope'

interface DashboardFeedCardProps {
  /** Id of the card (`cardDashboardAnnouncements`); the rows and the View All link build on it. */
  id: string
  title: string
  icon: ReactNode
  /** The page View All opens, at the right end of the card header. */
  viewAllPath: string
  isLoading: boolean
  error: unknown
  items: readonly RowListItem[]
  /** The friendly sentence shown when there is nothing to list. */
  emptyText: string
}

/**
 * A card that is one list: the title and its icon in the shared card header with View All at the right end of that header, then the rows, a short skeleton while they load, the API's text when the request fails, or one compact friendly
 * line when there is nothing to show. It is a card of its own (not a section inside another card), so the list has no second heading.
 */
export function DashboardFeedCard({ id, title, icon, viewAllPath, isLoading, error, items, emptyText }: DashboardFeedCardProps) {
  //#region Render
  return (
    <PortalCard id={id} title={title} icon={icon} actions={<CardLink id={`lnk${id}ViewAll`} to={viewAllPath} arrow primary description={`View All: ${title}`}>View All</CardLink>}>
      {isLoading ? (
        <Stack gap={2}>
          <Skeleton height="md" />
          <Skeleton height="md" />
        </Stack>
      ) : error ? (
        <Alert tone="danger" title={title}>{errorMessage(error)}</Alert>
      ) : items.length === 0 ? (
        <InlineEmpty>{emptyText}</InlineEmpty>
      ) : (
        <RowList id={id} items={items} />
      )}
    </PortalCard>
  )
  //#endregion
}
