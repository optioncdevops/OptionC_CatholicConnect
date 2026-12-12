import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack } from '@app/components/layout'
import { Alert, DiffText, EmptyState, PageSpinner, type DiffSegment } from '@app/components/ui'
import { useAIKnowledgeChangedLines } from '../hooks/useAIKnowledge'
import type { AIKnowledgePageKey } from '../types/AIKnowledge.types'

export interface AIKnowledgeChangedLinesProps {
  /** The page whose pack lines are compared with the Published version. */
  pageKey: AIKnowledgePageKey
  pageTitle: string
}

/** The pack lines of one page that a draft added (green) or removed (struck through) against the Published version, one line each. */
export function AIKnowledgeChangedLines({ pageKey, pageTitle }: AIKnowledgeChangedLinesProps) {
  //#region Hooks
  const { data, isLoading, error } = useAIKnowledgeChangedLines(pageKey)
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data && data.length === 0}>
        <EmptyState compact title="No Changed Lines" description="This page has no lines that differ from the published version." />
      </Show>
      {(data ?? []).map((line, index) => {
        const segment: DiffSegment = { text: line.line, kind: line.change === 'Removed' ? 'removed' : 'added' }
        return <DiffText key={`${line.change}-${String(index)}`} segments={[segment]} />
      })}
    </Stack>
  )
  //#endregion
}
