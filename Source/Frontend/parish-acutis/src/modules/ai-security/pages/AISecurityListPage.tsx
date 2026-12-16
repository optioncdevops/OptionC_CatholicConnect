import { useMemo, useState } from 'react'
import { Check, Eye, Undo2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, Select, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { loadAllAISecurityEvents, useAISecurityList, useAISecuritySummary } from '../hooks/useAISecurity'
import type { AISecurityListQuery, AISecurityRow } from '../types/AISecurity.types'
import {
  AI_SECURITY_PATHS, AI_SECURITY_PORTAL_OPTIONS, AI_SECURITY_SEVERITY_OPTIONS, AI_SECURITY_SEVERITY_TONES, AI_SECURITY_STATUS_OPTIONS, aiSecurityOrganization, aiSecurityRequestPreview,
  aiSecurityReviewedBy, aiSecurityTenantLabel, aiSecurityUser, categoryOptions, defaultSecurityFilters, toSecurityFilterQuery, toSecurityScopeQuery, type AISecurityFilters,
} from '../utils/aiSecurityUtils'
import { AISecurityReviewModal } from './partials/AISecurityReviewModal'
import { AISecuritySummaryCards } from './partials/AISecuritySummaryCards'
import { AISecurityTopUsers } from './partials/AISecurityTopUsers'

const PAGE_TITLE = 'AI Security'

/** The newest request first until the person sorts by another column; the column id is the sort key the API whitelists. */
const INITIAL_SECURITY_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'OccurredAt', desc: true }] }

/**
 * The blocked requests of the AI chat (menu "AI Security", feature 29 of the AI Integration group, staff only): the messages the assistant refused because they were harmful or forbidden, recorded
 * from the Diocese and Parish portals. The figures and the most frequent users follow the date range and portal; the list is paged, sorted, searched and filtered on the server. Anyone with the
 * page may read a request in full; a Read/Write role also marks it reviewed (with an optional note) or reopens it.
 */
export default function AISecurityListPage() {
  //#region Hooks
  const access = useFeatureAccess(AI_SECURITY_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_SECURITY_STATE)
  const [filters, setFilters] = useState<AISecurityFilters>(defaultSecurityFilters)
  const [selected, setSelected] = useState<AISecurityRow | null>(null)
  //#endregion

  //#region Functions
  // The summary follows the date range and portal; the list also follows the other filters and the table state (the query key holds the whole query).
  const summaryQuery = toSecurityScopeQuery(filters)
  const summary = useAISecuritySummary(summaryQuery)
  const query: AISecurityListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0] ? state.sorting[0].desc : true,
    ...toSecurityFilterQuery(filters),
  }
  const { data, isLoading, isFetching, error } = useAISecurityList(query)
  const categories = useMemo(() => categoryOptions(summary.data?.byCategory ?? []), [summary.data])
  //#endregion

  //#region Handlers
  /** A filter control: every change returns to the first page. */
  const handleFilterChange = <K extends keyof AISecurityFilters>(name: K) => (value: AISecurityFilters[K]) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleRangeChange = (range: DateRange) => { handleFilterChange('range')(range) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AISecurityRow>[]>(() => [
    { id: 'OccurredAt', header: 'When', accessorFn: (row) => formatUtcDateTime(row.occurredAt) },
    {
      id: 'TenantName',
      header: 'Organization',
      accessorFn: (row) => aiSecurityOrganization(row),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text as="span">{aiSecurityOrganization(row.original)}</Text>
          <Badge tone="info">{aiSecurityTenantLabel(row.original.tenantType)}</Badge>
        </Row>
      ),
    },
    { id: 'UserName', header: 'User', accessorFn: (row) => aiSecurityUser(row) },
    { id: 'roleName', header: 'Role', accessorFn: (row) => row.roleName ?? '-', enableSorting: false },
    { id: 'Category', header: 'Category', accessorFn: (row) => row.categoryName },
    {
      id: 'Severity',
      header: 'Severity',
      accessorFn: (row) => row.severityName,
      cell: ({ row }) => <Badge tone={AI_SECURITY_SEVERITY_TONES[row.original.severity] ?? 'neutral'} dot>{row.original.severityName}</Badge>,
    },
    { id: 'messageExcerpt', header: 'Request', accessorFn: (row) => aiSecurityRequestPreview(row), enableSorting: false },
    {
      id: 'isReviewed',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => (row.isReviewed ? 'Reviewed' : 'New'),
      cell: ({ row }) => (row.original.isReviewed
        ? (
          <Stack gap={1}>
            <Badge tone="success" dot>Reviewed</Badge>
            <Text size="xs" tone="muted">{aiSecurityReviewedBy(row.original)}</Text>
          </Stack>
        )
        : <Badge tone="warning" dot>New</Badge>),
    },
    actionsColumn<AISecurityRow>((row) => [
      access.canWrite
        ? {
          key: 'review',
          id: row.isReviewed ? 'menuItemReopenAISecurityEvent' : 'menuItemReviewAISecurityEvent',
          label: row.isReviewed ? 'Reopen' : 'Mark Reviewed',
          icon: <Icon as={row.isReviewed ? Undo2 : Check} />,
          onSelect: () => { setSelected(row) },
        }
        : { key: 'details', id: 'menuItemViewAISecurityEvent', label: 'View Details', icon: <Icon as={Eye} />, onSelect: () => { setSelected(row) } },
    ], (row) => aiSecurityUser(row)),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The requests the AI assistant blocked because they were harmful or forbidden, recorded from the Diocese and Parish assistants." />
      <Show when={summary.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
      </Show>
      <AISecuritySummaryCards summary={summary.data} loading={summary.isLoading} />
      <Show when={summary.data}>
        <AISecurityTopUsers users={summary.data?.topUsers ?? []} loading={summary.isFetching} />
      </Show>
      <FilterBar>
        <DateRangeField id="dtpSecurityRange" label="Date Range" value={filters.range} onChange={handleRangeChange} />
        <Select id="filterSecuritySeverity" label="Severity" placeholder="All Severities" searchable={false} value={filters.severity} options={[...AI_SECURITY_SEVERITY_OPTIONS]} onChange={handleFilterChange('severity')} />
        <Select id="filterSecurityPortal" label="Portal" placeholder="All Portals" searchable={false} value={filters.portal} options={[...AI_SECURITY_PORTAL_OPTIONS]} onChange={handleFilterChange('portal')} />
        <Select id="filterSecurityStatus" label="Status" placeholder="All Statuses" searchable={false} value={filters.status} options={[...AI_SECURITY_STATUS_OPTIONS]} onChange={handleFilterChange('status')} />
        <Select id="filterSecurityCategory" label="Category" placeholder="All Categories" searchable={false} value={filters.category} loading={summary.isLoading} options={categories} onChange={handleFilterChange('category')} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAISecurityEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-security-events"
        emptyTitle="No Blocked Requests Found"
        emptyDescription="Try a different date range, search or filter."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAISecurityEvents(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <AISecurityReviewModal row={selected} canWrite={access.canWrite} pageTitle={PAGE_TITLE} onClose={() => { setSelected(null) }} />
    </Stack>
  )
  //#endregion
}
