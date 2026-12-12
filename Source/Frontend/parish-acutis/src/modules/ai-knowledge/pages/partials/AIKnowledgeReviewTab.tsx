import { useMemo, useState } from 'react'
import { Eye, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PrimaryCard } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { AIKnowledgeChangedLines } from '../../components/AIKnowledgeChangedLines'
import { useAIKnowledgeDiff } from '../../hooks/useAIKnowledge'
import type { AIKnowledgeDiffItem, AIKnowledgeDiffQuery } from '../../types/AIKnowledge.types'
import { AI_KNOWLEDGE_CHANGE_TONES } from '../../utils/aiKnowledgeUtils'

export interface AIKnowledgeReviewTabProps {
  /** The draft that is reviewed. */
  versionId: number
  pageTitle: string
}

/**
 * The Review Changes section of a draft: the counts of what was added, changed and removed against the Published version, the pages that differ (paged on the server, sort keys `PageCode` and
 * `Change`) and, for one page, the pack lines that changed. A page is "Changed" when its pack differs; an added page has every line added.
 */
export function AIKnowledgeReviewTab({ versionId, pageTitle }: AIKnowledgeReviewTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewing, setViewing] = useState<AIKnowledgeDiffItem | null>(null)
  //#endregion

  //#region Functions
  const query: AIKnowledgeDiffQuery = { versionId, pageNumber: state.pageIndex + 1, pageSize: state.pageSize, sortBy: state.sorting[0]?.id, sortDescending: state.sorting[0]?.desc }
  const { data, isLoading, isFetching, error } = useAIKnowledgeDiff(query, true)
  const summary = data?.summary
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIKnowledgeDiffItem>[]>(() => [
    { id: 'PageCode', header: 'Page Code', accessorKey: 'pageCode' },
    {
      id: 'Change',
      header: 'Change',
      accessorKey: 'change',
      cell: ({ row }) => <Badge tone={AI_KNOWLEDGE_CHANGE_TONES[row.original.change] ?? 'neutral'}>{row.original.change}</Badge>,
    },
    { id: 'titleEn', header: 'Title', accessorFn: (row) => row.titleEn ?? '-', enableSorting: false },
    { id: 'routePath', header: 'Route', accessorFn: (row) => row.routePath ?? '-', enableSorting: false },
    actionsColumn<AIKnowledgeDiffItem>((row) => row.change === 'Removed'
      ? []
      : [{ key: 'lines', id: 'menuItemViewAIKnowledgeChangedLines', label: 'View Changed Lines', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } }], (row) => row.pageCode),
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={summary}>
        <PrimaryCard id="cardAIKnowledgeDiffSummary" title="Changes Against The Published Version">
          <Grid cols={4}>
            <Fact id="txtDiffPagesAdded" label="Pages Added" value={formatInteger(summary?.pagesAdded)} />
            <Fact id="txtDiffPagesChanged" label="Pages Changed" value={formatInteger(summary?.pagesChanged)} />
            <Fact id="txtDiffPagesRemoved" label="Pages Removed" value={formatInteger(summary?.pagesRemoved)} />
            <Fact id="txtDiffPagesUnchanged" label="Pages Unchanged" value={formatInteger(summary?.pagesUnchanged)} />
            <Fact id="txtDiffTermsAdded" label="Terms Added" value={formatInteger(summary?.termsAdded)} />
            <Fact id="txtDiffTermsChanged" label="Terms Changed" value={formatInteger(summary?.termsChanged)} />
            <Fact id="txtDiffTermsRemoved" label="Terms Removed" value={formatInteger(summary?.termsRemoved)} />
            <Fact id="txtDiffPublishedVersion" label="Published Version Id" value={summary?.publishedVersionId} />
          </Grid>
        </PrimaryCard>
      </Show>
      <DataTable
        id="tblAIKnowledgeDiff"
        columns={columns}
        data={data?.changes.items ?? []}
        getRowId={(row) => row.pageCode}
        loading={isLoading || isFetching}
        searchable={false}
        emptyTitle="No Changed Pages"
        emptyDescription="This draft has no page that differs from the published version."
        server={{ total: data?.changes.totalCount ?? 0, state, onStateChange: setState }}
      />
      {viewing ? (
        <Modal
          id="dlgAIKnowledgeChangedLines"
          open
          onClose={() => { setViewing(null) }}
          title="Changed Lines"
          description={viewing.pageCode}
          size="lg"
          footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIKnowledgeChangedLines" variant="outline" onClick={() => { setViewing(null) }}>Close</Button>}
        >
          <AIKnowledgeChangedLines pageKey={{ versionId, pageCode: viewing.pageCode }} pageTitle={pageTitle} />
        </Modal>
      ) : null}
    </Stack>
  )
  //#endregion
}
