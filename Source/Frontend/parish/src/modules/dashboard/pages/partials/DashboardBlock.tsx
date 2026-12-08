import type { ReactNode } from 'react'
import { Alert, Skeleton } from '@app/components/ui'
import { Row, Stack, Text } from '@app/components/layout'
import { CardLink, RowList, type RowListItem } from '@app/components/workspace'
import { errorMessage } from '@app/api/unwrapEnvelope'

interface DashboardBlockProps {
  /** Id of the block (`blockDashboardEvents`); the rows and the View All link build on it. */
  id: string
  title: string
  /** The page View All opens; no link when the block has none. */
  viewAllPath?: string
  /** The text of the link; `View All` when omitted. */
  viewAllLabel?: string
  isLoading: boolean
  error: unknown
  items: readonly RowListItem[]
  /** The sentence shown when there is nothing to list. */
  emptyText: string
  children?: ReactNode
}

/**
 * One block of a dashboard panel: a compact title in the application's own font with View All at its end, then the list, a short skeleton while it loads, the API's text when it fails, or one muted
 * line when it is empty, so a block that fails or has nothing to show stays small and never hides its neighbours (section-level loading, error and empty states). It is a labelled region, not a card.
 */
export function DashboardBlock({ id, title, viewAllPath, viewAllLabel = 'View All', isLoading, error, items, emptyText, children }: DashboardBlockProps) {
  //#region Render
  return (
    <Stack as="section" id={id} aria-label={title} gap={2}>
      <Row justify="between" wrap gap={2}>
        <Text weight="semibold">{title}</Text>
        {viewAllPath ? <CardLink id={`lnk${id}ViewAll`} to={viewAllPath} arrow description={`View all ${title.toLowerCase()}`}>{viewAllLabel}</CardLink> : null}
      </Row>
      {isLoading ? (
        <Stack gap={2}>
          <Skeleton height="md" />
          <Skeleton height="md" />
        </Stack>
      ) : error ? (
        <Alert tone="danger" title={title}>{errorMessage(error)}</Alert>
      ) : items.length === 0 ? (
        <Text tone="muted">{emptyText}</Text>
      ) : (
        <RowList id={id} items={items} />
      )}
      {children}
    </Stack>
  )
  //#endregion
}
