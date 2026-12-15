import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { loadAllAIFeedback, useAIFeedbackList } from '../../hooks/useAIFeedback'
import type { AIFeedbackListQuery, AIFeedbackRow } from '../../types/AIFeedback.types'
import {
  AI_FEEDBACK_COMMENT_OPTIONS, AI_FEEDBACK_RATING_OPTIONS, AI_FEEDBACK_RATING_TONES, aiFeedbackPageLabel, aiFeedbackRatingLabel, aiFeedbackSourceLabel, aiFeedbackTenantLabel,
  toFeedbackRatingQuery, toFeedbackScopeQuery, type AIFeedbackFilters, type AIFeedbackRatingFilters,
} from '../../utils/aiFeedbackUtils'

export interface AIFeedbackRatingsTabProps {
  pageTitle: string
  /** The date range, customer type and portal of the page. */
  filters: AIFeedbackFilters
  /** The problem with the date range, or `undefined`; the list waits until the range is valid. */
  rangeError: string | undefined
  /** The table state is kept by the page, so a change of the page filters can return the table to its first page. */
  state: TableState
  onStateChange: (state: TableState) => void
}

/** The filters before the person picks any: every rating, with or without a comment. */
const NO_FILTERS: AIFeedbackRatingFilters = { rating: null, withComment: null }

/**
 * The Ratings section: every thumbs up and down of the chat users in the date range, paged, sorted, searched (customer name) and filtered on the server. The list holds no question or answer text,
 * only who rated, where, how, the optional comment and whether the model or the FAQ answered. The column ids are the sort keys the API whitelists (`CreatedAt`, `CustomerName`, `Rating`).
 */
export function AIFeedbackRatingsTab({ pageTitle, filters, rangeError, state, onStateChange }: AIFeedbackRatingsTabProps) {
  //#region States
  const [ratingFilters, setRatingFilters] = useState<AIFeedbackRatingFilters>(NO_FILTERS)
  //#endregion

  //#region Functions
  const query: AIFeedbackListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0] ? state.sorting[0].desc : true,
    ...toFeedbackScopeQuery(filters),
    ...toFeedbackRatingQuery(ratingFilters),
  }
  const { data, isLoading, isFetching, error } = useAIFeedbackList(query, rangeError === undefined)
  //#endregion

  //#region Handlers
  /** A filter control of this tab: every change returns to the first page. */
  const handleFilterChange = (name: keyof AIFeedbackRatingFilters) => (value: string | null) => {
    setRatingFilters((current) => ({ ...current, [name]: value }))
    onStateChange({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIFeedbackRow>[]>(() => [
    { id: 'CreatedAt', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'CustomerName', header: 'Customer', accessorFn: (row) => row.customerName ?? '-' },
    { id: 'tenantType', header: 'Type', accessorFn: (row) => aiFeedbackTenantLabel(row.tenantType), enableSorting: false },
    { id: 'userName', header: 'User', accessorFn: (row) => row.userName ?? '-', enableSorting: false },
    { id: 'routePath', header: 'Page', accessorFn: (row) => aiFeedbackPageLabel(row.routePath), enableSorting: false },
    {
      id: 'Rating',
      header: 'Rating',
      accessorFn: (row) => aiFeedbackRatingLabel(row.rating),
      cell: ({ row }) => <Badge tone={AI_FEEDBACK_RATING_TONES[row.original.rating] ?? 'neutral'} dot>{aiFeedbackRatingLabel(row.original.rating)}</Badge>,
    },
    { id: 'comment', header: 'Comment', accessorFn: (row) => row.comment ?? '-', enableSorting: false },
    { id: 'answerSource', header: 'Answered By', accessorFn: (row) => aiFeedbackSourceLabel(row.answerSource), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <Select id="filterFeedbackRating" label="Rating" placeholder="All Ratings" searchable={false} value={ratingFilters.rating} options={[...AI_FEEDBACK_RATING_OPTIONS]} onChange={handleFilterChange('rating')} />
        <Select id="filterFeedbackComment" label="Comment" placeholder="All" searchable={false} value={ratingFilters.withComment} options={[...AI_FEEDBACK_COMMENT_OPTIONS]} onChange={handleFilterChange('withComment')} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAIFeedbackRatings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-feedback-ratings"
        emptyTitle="No Ratings Found"
        emptyDescription="Try a different date range, search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange }}
        exportAll={rangeError === undefined ? { load: () => loadAllAIFeedback(query), onError: (e) => { notify.failure(pageTitle, e) } } : undefined}
      />
    </Stack>
  )
  //#endregion
}
