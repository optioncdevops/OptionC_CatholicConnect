import { useMemo, useState } from 'react'
import { Pencil, Plus, Send, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatCompact } from '@app/utilities/format'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllAICustomers, useAIDioceses, useAICustomerList } from '../hooks/useAICustomers'
import type { AICustomerListQuery, AICustomerSummary } from '../types/AICustomer.types'
import {
  AI_CUSTOMER_PATHS, AI_CUSTOMER_STATUS_OPTIONS, AI_CUSTOMER_STATUS_TONES, AI_CUSTOMER_TENANT_TYPE_OPTIONS, aiCustomerKeyText, aiCustomerStatusLabel, aiCustomerTenantTypeLabel, dioceseOptions,
} from '../utils/aiCustomerUtils'
import { AICustomerTestMessageModal } from './partials/AICustomerTestMessageModal'

const PAGE_TITLE = 'AI Customers'

/**
 * The dioceses and parishes with the AI assistant (menu "AI Customers", feature 20): paged, sorted, searched and filtered on the server. The column ids are the sort keys the API
 * whitelists (`TenantName`, `BalanceTokens`, `UpdatedAt`); the other columns are not sortable. Tokens Left is what remains under the token limit of the key that serves the default model (No Limit when that key has none). The status is derived by the API (Active, Warning, Blocked, Disabled) and the Reason is the API's own text.
 */
export default function AICustomerListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_CUSTOMER_PATHS.list)
  const dioceses = useAIDioceses()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [tenantType, setTenantType] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [dioceseId, setDioceseId] = useState<string | null>(null)
  const [testing, setTesting] = useState<AICustomerSummary | null>(null)
  //#endregion

  //#region Functions
  // The server data follows the table state and the filters (the query key holds the whole query).
  const query: AICustomerListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    tenantType: toPositiveInt(tenantType),
    status: toPositiveInt(status),
    dioceseId: toPositiveInt(dioceseId),
  }
  const { data, isLoading, isFetching, error } = useAICustomerList(query)
  //#endregion

  //#region Handlers
  /** A filter select: a cleared select shows every row; every change returns to the first page. */
  const handleFilterChange = (set: (value: string | null) => void) => (value: string | null) => {
    set(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AICustomerSummary>[]>(() => [
    { id: 'tenantType', header: 'Type', accessorFn: (customer) => aiCustomerTenantTypeLabel(customer.tenantType), enableSorting: false },
    { id: 'TenantName', header: 'Customer', accessorKey: 'tenantName' },
    { id: 'dioceseName', header: 'Diocese', accessorKey: 'dioceseName', enableSorting: false },
    {
      id: 'isEnabled',
      header: 'Enabled',
      enableSorting: false,
      accessorFn: (customer) => (customer.isEnabled ? 'Yes' : 'No'),
      cell: ({ row }) => <Badge tone={row.original.isEnabled ? 'success' : 'neutral'}>{row.original.isEnabled ? 'Yes' : 'No'}</Badge>,
    },
    { id: 'keyMode', header: 'Key', accessorFn: aiCustomerKeyText, enableSorting: false },
    { id: 'allowedUserCount', header: 'Allowed Users', accessorKey: 'allowedUserCount', enableSorting: false },
    { id: 'BalanceTokens', header: 'Tokens Left', accessorFn: (customer) => (customer.balanceTokens === null ? 'No Limit' : formatCompact(customer.balanceTokens)) },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (customer) => aiCustomerStatusLabel(customer.status),
      cell: ({ row }) => <Badge tone={AI_CUSTOMER_STATUS_TONES[row.original.status]} dot>{aiCustomerStatusLabel(row.original.status)}</Badge>,
    },
    { id: 'statusReason', header: 'Reason', accessorFn: (customer) => customer.statusReasonText, enableSorting: false },
    { id: 'UpdatedAt', header: 'Updated', accessorFn: (customer) => formatUtcDateTime(customer.updatedAt) },
    actionsColumn<AICustomerSummary>((customer) => [
      { key: 'edit', id: 'menuItemEditAICustomer', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(AI_CUSTOMER_PATHS.edit, { state: { id: customer.id } }) } },
      { key: 'users', id: 'menuItemUsersAICustomer', label: 'Users', icon: <Icon as={Users} />, onSelect: () => { void navigate(AI_CUSTOMER_PATHS.users, { state: { id: customer.id } }) } },
      ...(access.canWrite
        ? [{ key: 'test', id: 'menuItemTestMessageAICustomer', label: 'Send Test Message', icon: <Icon as={Send} />, onSelect: () => { setTesting(customer) } }]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite}>
              <Button id="btnAddAICustomer" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(AI_CUSTOMER_PATHS.add) }}>Add AI Customer</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterTenantType" label="Type" placeholder="All Types" searchable={false} value={tenantType} options={[...AI_CUSTOMER_TENANT_TYPE_OPTIONS]} onChange={handleFilterChange(setTenantType)} />
        <Select id="filterStatus" label="Status" placeholder="All Statuses" searchable={false} value={status} options={[...AI_CUSTOMER_STATUS_OPTIONS]} onChange={handleFilterChange(setStatus)} />
        <Select id="filterDiocese" label="Diocese" placeholder="All Dioceses" value={dioceseId} loading={dioceses.isLoading} options={dioceseOptions(dioceses.data ?? [])} onChange={handleFilterChange(setDioceseId)} />
      </FilterBar>
      <DataTable
        id="tblAICustomers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="ai-customers"
        emptyTitle="No AI Customers Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first AI customer.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllAICustomers(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      {testing ? <AICustomerTestMessageModal accountId={testing.id} customerName={testing.tenantName} pageTitle={PAGE_TITLE} onClose={() => { setTesting(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
