import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { useAIKnowledgeFreshness } from '../hooks/useAIKnowledge'
import { AI_KNOWLEDGE_FRESHNESS_HINT, aiKnowledgeFreshnessText } from '../utils/aiKnowledgeUtils'

export interface AIKnowledgeFreshnessStripProps {
  pageTitle: string
}

/**
 * How current the Published catalog is, one note per active portal: the pages the live menu has that the catalog does not cover, the orphaned and the thin pages and the FAQ entries that need a review.
 * A portal whose counts are all zero (menu readable, a version published) is green; any other is a warning with the hint of what to do. A publish refetches it.
 */
export function AIKnowledgeFreshnessStrip({ pageTitle }: AIKnowledgeFreshnessStripProps) {
  //#region Hooks
  const { data, isLoading, error } = useAIKnowledgeFreshness()
  //#endregion

  //#region Render
  if (isLoading) return <Skeleton height="md" />
  if (error) return <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
  const rows = data ?? []
  return (
    <Stack gap={2}>
      {rows.map((row) => (
        <Alert key={row.portalCode} tone={row.isUpToDate ? 'success' : 'warning'} title={`${row.portalName} Catalog`}>{aiKnowledgeFreshnessText(row)}</Alert>
      ))}
      <Show when={rows.some((row) => !row.isUpToDate)}>
        <Text id="txtKnowledgeFreshnessHint" tone="muted">{AI_KNOWLEDGE_FRESHNESS_HINT}</Text>
      </Show>
    </Stack>
  )
  //#endregion
}
