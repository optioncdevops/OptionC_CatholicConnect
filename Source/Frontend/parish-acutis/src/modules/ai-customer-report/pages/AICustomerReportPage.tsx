import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select, type DateRange } from '@app/components/formControls'
import { Fact, FilterBar, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, PrimaryCard } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { loadAllAICustomerReport, useAICustomerReport } from '../hooks/useAICustomerReport'
import type { AICustomerReportQuery, AICustomerReportRow } from '../types/AICustomerReport.types'
import {
  AI_CUSTOMER_REPORT_STATUS_OPTIONS, AI_CUSTOMER_REPORT_TYPE_OPTIONS, AI_CUSTOMER_REPORT_USAGE_OPTIONS, aiCustomerReportAccessLabel, aiCustomerReportDiocese, aiCustomerReportLastUsedLabel,
  aiCustomerReportLimitLabel, aiCustomerReportStatusLabel, aiCustomerReportTypeLabel, defaultCustomerReportFilters, toCustomerReportFilterQuery, type AICustomerReportFilters,
} from '../utils/aiCustomerReportUtils'
import { validateCustomerReportRange } from '../validators/AICustomerReport.validator'

const PAGE_TITLE = 'AI Customer Report'

/** The customers with the most weighted tokens first until the person sorts by another column; the column id is the sort key the API whitelists. */
const INITIAL_REPORT_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'WeightedTokens', desc: true }] }

/**
 * The AI customer report (menu "AI Customer Report" of the AI Integration group, staff only): every diocese and parish customer with whether its AI assistant is enabled, which users may use it
 * and how many tokens it spent in the date range. The totals cover the whole report; the list is paged, sorted, searched (customer name) and filtered on the server. The page only reads.
 * The column ids are the sort keys the API whitelists (`CustomerName`, `IsEnabled`, `Requests`, `WeightedTokens`, `LastUsedAt`).
 */
export default function AICustomerReportPage() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_REPORT_STATE)
  const [filters, setFilters] = useState<AICustomerReportFilters>(defaultCustomerReportFilters)
  //#endregion

  //#region Functions
  // The query waits until the range is valid (both dates, in order, within the API's longest range); the query key holds the whole query.
  const rangeError = validateCustomerReportRange(filters.range.from, filters.range.to)
  const query: AICustomerReportQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    ...toCustomerReportFilterQuery(filters),
  }
  const { data, isLoading, isFetching, error } = useAICustomerReport(query, rangeError === undefined)
  const totals = data?.totals
  //#endregion

  //#region Handlers
  /** A filter control: every change returns to the first page. */
  const handleFilterChange = <K extends keyof AICustomerReportFilters>(name: K) => (value: AICustomerReportFilters[K]) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleRangeChange = (range: DateRange) => { handleFilterChange('range')(range) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AICustomerReportRow>[]>(() => [
    { id: 'CustomerName', header: 'Customer', accessorFn: (row) => row.customerName },
    { id: 'tenantType', header: 'Type', accessorFn: (row) => aiCustomerReportTypeLabel(row.tenantType), enableSorting: false },
    { id: 'dioceseName', header: 'Diocese', accessorFn: (row) => aiCustomerReportDiocese(row), enableSorting: false },
    {
      id: 'IsEnabled',
      header: 'AI Status',
      accessorFn: (row) => aiCustomerReportStatusLabel(row),
      cell: ({ row }) => <Badge tone={row.original.isEnabled ? 'success' : 'neutral'} dot>{aiCustomerReportStatusLabel(row.original)}</Badge>,
    },
    { id: 'userAccess', header: 'User Access', accessorFn: (row) => aiCustomerReportAccessLabel(row), enableSorting: false },
    { id: 'activeUserCount', header: 'Active Users', accessorFn: (row) => formatInteger(row.activeUserCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'Requests', header: 'Requests', accessorFn: (row) => formatInteger(row.requests), meta: { align: 'right' } },
    { id: 'WeightedTokens', header: 'Weighted Tokens', accessorFn: (row) => formatInteger(row.weightedTokens), meta: { align: 'right' } },
    { id: 'inputTokens', header: 'Input Tokens', accessorFn: (row) => formatInteger(row.inputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'outputTokens', header: 'Output Tokens', accessorFn: (row) => formatInteger(row.outputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'faqAnswerCount', header: 'FAQ Answers', accessorFn: (row) => formatInteger(row.faqAnswerCount), enableSorting: false, meta: { align: 'right' } },
    { id: 'savedTokens', header: 'Tokens Saved By FAQ', accessorFn: (row) => formatInteger(row.savedTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'tokenLimit', header: 'Token Limit', accessorFn: (row) => aiCustomerReportLimitLabel(row), enableSorting: false, meta: { align: 'right' } },
    { id: 'tokensUsed', header: 'Tokens Used', accessorFn: (row) => formatInteger(row.tokensUsed), enableSorting: false, meta: { align: 'right' } },
    { id: 'tokensRemaining', header: 'Tokens Remaining', accessorFn: (row) => formatInteger(row.tokensRemaining), enableSorting: false, meta: { align: 'right' } },
    { id: 'LastUsedAt', header: 'Last Used', accessorFn: (row) => aiCustomerReportLastUsedLabel(row.lastUsedAt) },
    { id: 'thumbsUp', header: 'Thumbs Up', accessorFn: (row) => formatInteger(row.thumbsUp), enableSorting: false, meta: { align: 'right' } },
    { id: 'thumbsDown', header: 'Thumbs Down', accessorFn: (row) => formatInteger(row.thumbsDown), enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Every diocese and parish customer: whether the AI assistant is on, who may use it and how many tokens it spent." />
      <FilterBar>
        <DateRangeField id="dtpCustomerReportRange" label="Date Range" value={filters.range} onChange={handleRangeChange} error={rangeError} />
        <Select id="filterCustomerReportType" label="Customer Type" placeholder="All Types" searchable={false} value={filters.tenantType} options={[...AI_CUSTOMER_REPORT_TYPE_OPTIONS]} onChange={handleFilterChange('tenantType')} />
        <Select id="filterCustomerReportStatus" label="AI Status" placeholder="All Statuses" searchable={false} value={filters.status} options={[...AI_CUSTOMER_REPORT_STATUS_OPTIONS]} onChange={handleFilterChange('status')} />
        <Select id="filterCustomerReportUsage" label="Usage" placeholder="All Usage" searchable={false} value={filters.usage} options={[...AI_CUSTOMER_REPORT_USAGE_OPTIONS]} onChange={handleFilterChange('usage')} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={totals}>
        <PrimaryCard id="cardCustomerReportTotals" title="Totals">
          <Stack gap={4}>
            <Grid cols={5}>
              <Fact id="txtTotalCustomers" label="Customers" value={formatInteger(totals?.customerCount)} />
              <Fact id="txtTotalEnabled" label="Enabled" value={formatInteger(totals?.enabledCount)} />
              <Fact id="txtTotalDisabled" label="Disabled" value={formatInteger(totals?.disabledCount)} />
              <Fact id="txtTotalWithUsage" label="With Usage" value={formatInteger(totals?.withUsageCount)} />
              <Fact id="txtTotalRequests" label="Requests" value={formatInteger(totals?.requests)} />
            </Grid>
            <Grid cols={5}>
              <Fact id="txtTotalWeighted" label="Weighted Tokens" value={formatInteger(totals?.weightedTokens)} />
              <Fact id="txtTotalInput" label="Input Tokens" value={formatInteger(totals?.inputTokens)} />
              <Fact id="txtTotalOutput" label="Output Tokens" value={formatInteger(totals?.outputTokens)} />
              <Fact id="txtTotalFaqAnswers" label="FAQ Answers" value={formatInteger(totals?.faqAnswerCount)} />
              <Fact id="txtTotalSavedTokens" label="Tokens Saved By FAQ" value={formatInteger(totals?.savedTokens)} />
            </Grid>
          </Stack>
        </PrimaryCard>
      </Show>
      <DataTable
        id="tblAICustomerReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${String(row.tenantType)}-${String(row.accountId)}-${row.customerName}`}
        loading={isLoading || isFetching}
        exportFileName="ai-customer-report"
        emptyTitle="No Customers Found"
        emptyDescription="Try a different date range, search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={rangeError === undefined ? { load: () => loadAllAICustomerReport(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } } : undefined}
      />
    </Stack>
  )
  //#endregion
}
