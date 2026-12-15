import { useMemo, useState } from 'react'
import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllAIFeedbackQuestions, useAIFeedbackQuestions } from '../../hooks/useAIFeedback'
import type { AIFeedbackQuestionListQuery, AIFeedbackQuestionRow } from '../../types/AIFeedback.types'
import {
  AI_FEEDBACK_FAQ_PATHS, AI_FEEDBACK_STATUS_OPTIONS, AI_FEEDBACK_STATUS_TONES, aiFeedbackLanguageLabel, aiFeedbackPageLabel, aiFeedbackPortalLabel, aiFeedbackStatusLabel,
  type AIFeedbackFilters,
} from '../../utils/aiFeedbackUtils'
import { AIFeedbackQuestionModal } from './AIFeedbackQuestionModal'

export interface AIFeedbackLearningTabProps {
  pageTitle: string
  /** Only the portal of the page filters applies to this list (the questions carry no customer and are not limited by date). */
  filters: AIFeedbackFilters
  /** The table state is kept by the page, so a change of the portal can return the table to its first page. */
  state: TableState
  onStateChange: (state: TableState) => void
}

/**
 * The Learning section: the screened sample questions of the chat with their thumbs up and down and what became of them (learned as a FAQ answer, blocked by thumbs down, or waiting for enough thumbs
 * up), paged, sorted, searched (the sample question) and filtered on the server. A row opens a read-only dialog with the question and answer text, and a learned question links to its FAQ entry.
 * The column ids are the sort keys the API whitelists (`ThumbsDownCount`, `ThumbsUpCount`, `AskCount`, `LastAskedAt`).
 */
export function AIFeedbackLearningTab({ pageTitle, filters, state, onStateChange }: AIFeedbackLearningTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const faqAccess = useFeatureAccess(AI_FEEDBACK_FAQ_PATHS.page)
  //#endregion

  //#region States
  const [status, setStatus] = useState<string | null>(null)
  const [selected, setSelected] = useState<AIFeedbackQuestionRow | null>(null)
  //#endregion

  //#region Functions
  const query: AIFeedbackQuestionListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0] ? state.sorting[0].desc : true,
    portal: filters.portal ?? undefined,
    status: toPositiveInt(status),
  }
  const { data, isLoading, isFetching, error } = useAIFeedbackQuestions(query)
  //#endregion

  //#region Handlers
  /** A new status returns to the first page. */
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    onStateChange({ ...state, pageIndex: 0 })
  }

  /** Opens the FAQ entry the question was learned as, in the edit form of the AI FAQ page (the entry id travels in `location.state`). */
  const handleOpenFaq = (faqId: number) => { void navigate(AI_FEEDBACK_FAQ_PATHS.edit, { state: { id: faqId } }) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIFeedbackQuestionRow>[]>(() => [
    actionsColumn<AIFeedbackQuestionRow>((row) => [
      { key: 'view', id: 'menuItemViewAIFeedbackQuestion', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setSelected(row) } },
    ], (row) => row.sampleQuestion ?? ''),
    { id: 'sampleQuestion', header: 'Question', accessorFn: (row) => row.sampleQuestion ?? '-', enableSorting: false },
    { id: 'portal', header: 'Portal', accessorFn: (row) => aiFeedbackPortalLabel(row.portal), enableSorting: false },
    { id: 'routePath', header: 'Page', accessorFn: (row) => aiFeedbackPageLabel(row.routePath), enableSorting: false },
    { id: 'language', header: 'Language', accessorFn: (row) => aiFeedbackLanguageLabel(row.language), enableSorting: false },
    { id: 'AskCount', header: 'Asked', accessorFn: (row) => formatInteger(row.askCount), meta: { align: 'right' } },
    { id: 'ThumbsUpCount', header: 'Thumbs Up', accessorFn: (row) => formatInteger(row.thumbsUpCount), meta: { align: 'right' } },
    { id: 'ThumbsDownCount', header: 'Thumbs Down', accessorFn: (row) => formatInteger(row.thumbsDownCount), meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => aiFeedbackStatusLabel(row.status),
      cell: ({ row }) => <Badge tone={AI_FEEDBACK_STATUS_TONES[row.original.status] ?? 'neutral'} dot>{aiFeedbackStatusLabel(row.original.status)}</Badge>,
    },
    { id: 'LastAskedAt', header: 'Last Asked', accessorFn: (row) => formatUtcDateTime(row.lastAskedAt) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <Select id="filterFeedbackStatus" label="Status" placeholder="All Statuses" searchable={false} value={status} options={[...AI_FEEDBACK_STATUS_OPTIONS]} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAIFeedbackLearning"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-feedback-learning"
        emptyTitle="No Questions Found"
        emptyDescription="Try a different search or filter."
        onRowClick={setSelected}
        server={{ total: data?.totalCount ?? 0, state, onStateChange }}
        exportAll={{ load: () => loadAllAIFeedbackQuestions(query), onError: (e) => { notify.failure(pageTitle, e) } }}
      />
      <AIFeedbackQuestionModal row={selected} canOpenFaq={faqAccess.canRead} onOpenFaq={handleOpenFaq} onClose={() => { setSelected(null) }} />
    </Stack>
  )
  //#endregion
}
