import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { DateRangeField, type DateRange } from '@app/components/formControls'
import { Fact, FilterBar, Grid, Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard } from '@app/components/ui'
import { formatInteger, formatPercent } from '@app/utilities/numberFormat'
import { useAIUsageSummary } from '../../hooks/useAIUsage'
import type { AIUsageSummaryQuery, AIUsageSummaryRow } from '../../types/AIUsage.types'
import { aiUsageTenantLabel, defaultUsageRange } from '../../utils/aiUsageUtils'
import { validateUsageRange } from '../../validators/AIUsage.validator'

export interface AIUsageSummaryTabProps {
  pageTitle: string
}

/**
 * The Usage Summary section: one row per customer for a date range (both dates are required, at most 400 days), with the totals of the whole range. The column ids are the sort keys the API
 * whitelists (`AccountName`, `Requests`, `WeightedTokens`); the table search matches the customer name on the server.
 */
export function AIUsageSummaryTab({ pageTitle }: AIUsageSummaryTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(() => {
    const { dateFrom, dateTo } = defaultUsageRange()
    return { from: dateFrom, to: dateTo }
  })
  //#endregion

  //#region Functions
  // The query waits until the range is valid (both dates, in order, within the API's longest range).
  const rangeError = validateUsageRange(range.from, range.to, true)
  const query: AIUsageSummaryQuery = {
    dateFrom: range.from,
    dateTo: range.to,
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useAIUsageSummary(query, rangeError === undefined)
  const totals = data?.totals
  //#endregion

  //#region Handlers
  /** A new range returns to the first page. */
  const handleRangeChange = (next: DateRange) => {
    setRange(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIUsageSummaryRow>[]>(() => [
    { id: 'AccountName', header: 'Customer', accessorFn: (row) => row.accountName ?? '-' },
    { id: 'tenantType', header: 'Type', accessorFn: (row) => aiUsageTenantLabel(row.tenantType), enableSorting: false },
    { id: 'Requests', header: 'Requests', accessorFn: (row) => formatInteger(row.requests), meta: { align: 'right' } },
    { id: 'WeightedTokens', header: 'Weighted Tokens', accessorFn: (row) => formatInteger(row.weightedTokens), meta: { align: 'right' } },
    { id: 'inputTokens', header: 'Input Tokens', accessorFn: (row) => formatInteger(row.inputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'outputTokens', header: 'Output Tokens', accessorFn: (row) => formatInteger(row.outputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'faqAnswerCount', header: 'FAQ Answers', accessorFn: (row) => formatInteger(row.faqAnswerCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'savedTokens', header: 'Tokens Saved By FAQ', accessorFn: (row) => formatInteger(row.savedTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'cacheHitRatio', header: 'Cache Hit Ratio', accessorFn: (row) => formatPercent(row.cacheHitRatio), enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <DateRangeField id="dtpSummaryRange" label="Date Range" value={range} onChange={handleRangeChange} error={rangeError} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={totals}>
        <PrimaryCard id="cardUsageTotals" title="Totals">
          <Stack gap={4}>
            <Grid cols={4}>
              <Fact id="txtTotalRequests" label="Requests" value={formatInteger(totals?.requests)} />
              <Fact id="txtTotalWeighted" label="Weighted Tokens" value={formatInteger(totals?.weightedTokens)} />
              <Fact id="txtTotalInput" label="Input Tokens" value={formatInteger(totals?.inputTokens)} />
              <Fact id="txtTotalOutput" label="Output Tokens" value={formatInteger(totals?.outputTokens)} />
            </Grid>
            <Grid cols={3}>
              <Fact id="txtTotalFaqAnswers" label="FAQ Answers" value={formatInteger(totals?.faqAnswerCount)} />
              <Fact id="txtTotalSavedTokens" label="Tokens Saved By FAQ" value={formatInteger(totals?.savedTokens)} />
              <Fact id="txtTotalCacheHitRatio" label="Cache Hit Ratio" value={formatPercent(totals?.cacheHitRatio)} />
            </Grid>
          </Stack>
        </PrimaryCard>
      </Show>
      <DataTable
        id="tblAIUsageSummary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.accountId)}
        loading={isLoading || isFetching}
        exportFileName="ai-usage-summary"
        emptyTitle="No Usage Found"
        emptyDescription="Try a different date range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
