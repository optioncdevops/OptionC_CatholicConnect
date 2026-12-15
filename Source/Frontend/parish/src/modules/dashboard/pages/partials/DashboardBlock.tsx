import type { ReactNode } from 'react'
import { Alert, Skeleton } from '@app/components/ui'
import { Stack } from '@app/components/layout'
import { InlineEmpty, PortalSection } from '@app/components/portal'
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
  /** The friendly sentence shown when there is nothing to list. */
  emptyText: string
  /** The small icon before the heading of the block. */
  icon?: ReactNode
  children?: ReactNode
}

/**
 * One titled part of a Parish Life card (a `PortalSection`, not a card): its heading with the View All or View Calendar link at its end, then the list, a short skeleton while it loads, the API's text when it fails, or one compact
 * friendly line when it is empty, so a part that fails or has nothing to show stays as short as its heading and the link stays available.
 */
export function DashboardBlock({ id, title, viewAllPath, viewAllLabel = 'View All', isLoading, error, items, emptyText, icon, children }: DashboardBlockProps) {
  //#region Render
  return (
    <PortalSection id={id} title={title} icon={icon} actions={viewAllPath ? <CardLink id={`lnk${id}ViewAll`} to={viewAllPath} arrow primary description={`${viewAllLabel}: ${title}`}>{viewAllLabel}</CardLink> : undefined}>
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
      {children}
    </PortalSection>
  )
  //#endregion
}
