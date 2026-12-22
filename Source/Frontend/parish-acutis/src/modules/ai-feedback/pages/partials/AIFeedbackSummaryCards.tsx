import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { AlertTriangle, BookMarked, ClipboardList, MessageSquareText, Percent, ThumbsDown, ThumbsUp } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import { Stack, StatCard, MetricBar } from '@app/components/layout'
import { Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatInteger, formatPercent } from '@app/utilities/numberFormat'
import type { AIFeedbackPortalCount, AIFeedbackSummary } from '../../types/AIFeedback.types'
import { aiFeedbackPortalLabel } from '../../utils/aiFeedbackUtils'

export interface AIFeedbackSummaryCardsProps {
  /** The figures of the date range, customer type and portal; `undefined` until the first load. */
  summary: AIFeedbackSummary | undefined
  loading: boolean
}

/**
 * The figures above the tabs: the ratings of the range, how many were helpful, how many carry a comment, how many questions the FAQ learned using the feedback and how many FAQ answers were flagged
 * for review, with the ratings of each portal below. A skeleton stands in until the first load.
 */
export function AIFeedbackSummaryCards({ summary, loading }: AIFeedbackSummaryCardsProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AIFeedbackPortalCount>[]>(() => [
    { id: 'portal', header: 'Portal', accessorFn: (row) => aiFeedbackPortalLabel(row.portal), enableSorting: false },
    { id: 'thumbsUp', header: 'Thumbs Up', accessorFn: (row) => formatInteger(row.thumbsUp), enableSorting: false, meta: { align: 'right' } },
    { id: 'thumbsDown', header: 'Thumbs Down', accessorFn: (row) => formatInteger(row.thumbsDown), enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  if (loading && summary === undefined) return <Skeleton height="lg" />
  return (
    <Stack gap={6}>
      <MetricBar>
        <StatCard id="txtFeedbackTotal" label="Total Ratings" value={formatInteger(summary?.totalRatings)} icon={<Icon as={ClipboardList} />} muted={!summary?.totalRatings} />
        <StatCard id="txtFeedbackUp" label="Thumbs Up" value={formatInteger(summary?.thumbsUp)} icon={<Icon as={ThumbsUp} />} muted={!summary?.thumbsUp} />
        <StatCard id="txtFeedbackDown" label="Thumbs Down" value={formatInteger(summary?.thumbsDown)} icon={<Icon as={ThumbsDown} />} tone="danger" muted={!summary?.thumbsDown} />
        <StatCard id="txtFeedbackHelpful" label="Helpful Ratio" value={formatPercent(summary?.helpfulRatio)} icon={<Icon as={Percent} />} muted={summary?.helpfulRatio == null} />
        <StatCard id="txtFeedbackComments" label="With Comments" value={formatInteger(summary?.withCommentCount)} icon={<Icon as={MessageSquareText} />} tone="info" muted={!summary?.withCommentCount} />
        <StatCard id="txtFeedbackLearned" label="Learned Using Feedback" value={formatInteger(summary?.learnedFromFeedbackCount)} icon={<Icon as={BookMarked} />} tone="info" muted={!summary?.learnedFromFeedbackCount} />
        <StatCard id="txtFeedbackFlagged" label="Answers Flagged For Review" value={formatInteger(summary?.flaggedFaqCount)} icon={<Icon as={AlertTriangle} />} tone="warning" muted={!summary?.flaggedFaqCount} />
      </MetricBar>
      <PrimaryCard id="cardFeedbackByPortal" title="Ratings By Portal" flush>
        <DataTable
          id="tblAIFeedbackByPortal"
          embedded
          columns={columns}
          data={summary?.byPortal ?? []}
          getRowId={(row) => row.portal}
          loading={loading}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Ratings Found"
          emptyDescription="Nobody rated an answer in this range."
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
