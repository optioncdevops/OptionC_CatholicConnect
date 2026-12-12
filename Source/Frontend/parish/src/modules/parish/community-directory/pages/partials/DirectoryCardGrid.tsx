import type { ReactNode } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Skeleton } from '@app/components/ui'
import { COMMUNITY_DIRECTORY_PAGE_TITLE } from '../../utils/communityDirectoryUtils'

/** Placeholder tiles while the first page loads. */
const SKELETON_KEYS = ['one', 'two', 'three'] as const

interface DirectoryCardGridProps {
  /** Base id: the grid is `{id}`, the "Show More" button `btn{id}More`. */
  id: string
  loading: boolean
  error: unknown
  isEmpty: boolean
  emptyTitle: string
  emptyDescription: string
  /** More rows wait on the server. */
  hasMore?: boolean
  loadingMore?: boolean
  onMore?: () => void
  children?: ReactNode
}

/** A tab's cards in a grid (three columns from a large screen up): the loader, the error, the empty state and "Show More" for the next page. */
export default function DirectoryCardGrid({ id, loading, error, isEmpty, emptyTitle, emptyDescription, hasMore, loadingMore, onMore, children }: DirectoryCardGridProps) {
  //#region Render
  if (error) return <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(error)}</Alert>
  if (loading) {
    return (
      <Grid cols={3}>
        {SKELETON_KEYS.map((key) => <Skeleton key={key} height="lg" />)}
      </Grid>
    )
  }
  if (isEmpty) return <EmptyState title={emptyTitle} description={emptyDescription} compact />

  return (
    <Stack gap={4}>
      <Grid id={id} cols={3}>{children}</Grid>
      <Show when={hasMore}>
        <Row justify="center">
          <Button id={`btn${id}More`} variant="outline" loading={loadingMore} onClick={onMore}>Show More</Button>
        </Row>
      </Show>
    </Stack>
  )
  //#endregion
}
