import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select, type DateRange } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllAIUsage, useAIAccounts, useAIModels, useAIUsageList } from '../../hooks/useAIUsage'
import type { AIUsageListQuery, AIUsageRow } from '../../types/AIUsage.types'
import { AI_USAGE_OUTCOME_OPTIONS, AI_USAGE_OUTCOME_TONES, accountOptions, aiUsageKeySourceLabel, aiUsageOutcomeLabel, aiUsageSourceLabel, aiUsageTenantLabel, modelOptions } from '../../utils/aiUsageUtils'
import { validateUsageRange } from '../../validators/AIUsage.validator'

/** How many customers the account select asks for at a time; the person narrows the list by typing (the API searches on the server). */
const ACCOUNT_CHOICE_PAGE_SIZE = 20

/** The sort key the customer list whitelists for the customer name. */
const ACCOUNT_SORT_KEY = 'TenantName'

/** The detail shows the newest request first until the person sorts by another column. */
const DETAIL_START_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'CreatedAt', desc: true }] }

const NO_RANGE: DateRange = { from: '', to: '' }

export interface AIUsageDetailTabProps {
  pageTitle: string
}

/**
 * The Usage Detail section: every request of the AI assistant, paged, sorted and filtered on the server (date range, customer, model, outcome). The column ids are the sort keys the API
 * whitelists (`CreatedAt`, `WeightedTokens`); both dates are optional here, and the range may be at most 400 days.
 */
export function AIUsageDetailTab({ pageTitle }: AIUsageDetailTabProps) {
  //#region Hooks
  const models = useAIModels()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(DETAIL_START_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [accountId, setAccountId] = useState<string | null>(null)
  const [modelId, setModelId] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [accountSearch, setAccountSearch] = useState('')
  //#endregion

  //#region Functions
  const debouncedAccountSearch = useDebounce(accountSearch, appConfig.searchDebounceMs)
  const accounts = useAIAccounts({ pageNumber: 1, pageSize: ACCOUNT_CHOICE_PAGE_SIZE, search: debouncedAccountSearch || undefined, sortBy: ACCOUNT_SORT_KEY })
  const rangeError = validateUsageRange(range.from, range.to, false)
  const query: AIUsageListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0] ? state.sorting[0].desc : true,
    dateFrom: range.from || undefined,
    dateTo: range.to || undefined,
    accountId: toPositiveInt(accountId),
    modelId: toPositiveInt(modelId),
    status: toPositiveInt(status),
  }
  const { data, isLoading, isFetching, error } = useAIUsageList(query, rangeError === undefined)
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const backToFirstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }

  const handleRangeChange = (next: DateRange) => {
    setRange(next)
    backToFirstPage()
  }

  const handleFilterChange = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
    backToFirstPage()
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIUsageRow>[]>(() => [
    { id: 'CreatedAt', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'accountName', header: 'Customer', accessorFn: (row) => row.accountName ?? '-', enableSorting: false },
    { id: 'tenantType', header: 'Type', accessorFn: (row) => aiUsageTenantLabel(row.tenantType), enableSorting: false },
    { id: 'userName', header: 'User', accessorFn: (row) => row.userName ?? '-', enableSorting: false },
    { id: 'source', header: 'Answered By', accessorFn: (row) => aiUsageSourceLabel(row.source), enableSorting: false },
    { id: 'providerName', header: 'Provider', accessorFn: (row) => row.providerName ?? '-', enableSorting: false },
    { id: 'modelCode', header: 'Model', accessorFn: (row) => row.modelCode ?? '-', enableSorting: false },
    { id: 'keySource', header: 'Key', accessorFn: (row) => aiUsageKeySourceLabel(row.keySource), enableSorting: false },
    { id: 'inputTokens', header: 'Input Tokens', accessorFn: (row) => formatInteger(row.inputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'outputTokens', header: 'Output Tokens', accessorFn: (row) => formatInteger(row.outputTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'cacheReadTokens', header: 'Cache Read Tokens', accessorFn: (row) => formatInteger(row.cacheReadTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'cacheWriteTokens', header: 'Cache Write Tokens', accessorFn: (row) => formatInteger(row.cacheWriteTokens), enableSorting: false, meta: { align: 'right' } },
    { id: 'WeightedTokens', header: 'Weighted Tokens', accessorFn: (row) => formatInteger(row.weightedTokens), meta: { align: 'right' } },
    { id: 'savedTokens', header: 'Tokens Saved', accessorFn: (row) => formatInteger(row.savedTokens), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'outcome',
      header: 'Outcome',
      enableSorting: false,
      accessorFn: (row) => aiUsageOutcomeLabel(row.outcome),
      cell: ({ row }) => <Badge tone={AI_USAGE_OUTCOME_TONES[row.original.outcome] ?? 'neutral'} dot>{aiUsageOutcomeLabel(row.original.outcome)}</Badge>,
    },
    { id: 'errorCode', header: 'Error Code', accessorFn: (row) => row.errorCode ?? '-', enableSorting: false },
    { id: 'isEstimated', header: 'Estimated', accessorFn: (row) => (row.isEstimated ? 'Yes' : 'No'), enableSorting: false },
    { id: 'isBillable', header: 'Billable', accessorFn: (row) => (row.isBillable ? 'Yes' : 'No'), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <DateRangeField id="dtpUsageRange" label="Date Range" value={range} onChange={handleRangeChange} error={rangeError} />
        <Select
          id="filterUsageAccount"
          label="Customer"
          placeholder="All Customers"
          value={accountId}
          loading={accounts.isFetching}
          options={accountOptions(accounts.data ?? [])}
          error={accounts.error ? errorMessage(accounts.error) : undefined}
          onSearch={setAccountSearch}
          onChange={handleFilterChange(setAccountId)}
        />
        <Select
          id="filterUsageModel"
          label="Model"
          placeholder="All Models"
          value={modelId}
          loading={models.isLoading}
          options={modelOptions(models.data ?? [])}
          error={models.error ? errorMessage(models.error) : undefined}
          onChange={handleFilterChange(setModelId)}
        />
        <Select id="filterUsageStatus" label="Outcome" placeholder="All Outcomes" searchable={false} value={status} options={[...AI_USAGE_OUTCOME_OPTIONS]} onChange={handleFilterChange(setStatus)} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAIUsageDetail"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="ai-usage-detail"
        initiallyHidden={['tenantType', 'cacheReadTokens', 'cacheWriteTokens', 'errorCode', 'isEstimated', 'isBillable']}
        emptyTitle="No Usage Found"
        emptyDescription="Try a different date range or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={rangeError === undefined ? { load: () => loadAllAIUsage(query), onError: (e) => { notify.failure(pageTitle, e) } } : undefined}
      />
    </Stack>
  )
  //#endregion
}
