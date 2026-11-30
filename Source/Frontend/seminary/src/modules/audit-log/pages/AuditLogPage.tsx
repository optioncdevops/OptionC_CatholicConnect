import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { DateRangeField, Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { useAuditLog } from '../hooks/useAuditLog'
import type { AuditEntry, AuditFilters } from '../types/AuditLog.types'
import { ACTION_OPTIONS, ACTION_TONE, EMPTY_AUDIT_FILTERS, filterAudit, userOptions } from '../utils/auditLogUtils'

const PAGE_TITLE = 'Audit Log'

/**
 * Administration > Audit Log: who did what and when, read only, newest first. Sensitive views (a psychological report opened) and refused requests
 * (a spiritual director trying to vote, a document without the right) are written here too. Filters: date range, user, kind of action; Export writes Excel.
 */
export default function AuditLogPage() {
  //#region Hooks
  const { data = [], isLoading, isFetching, error, refetch } = useAuditLog()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<AuditFilters>(EMPTY_AUDIT_FILTERS)
  //#endregion

  //#region Functions
  const rows = useMemo(() => filterAudit(data, filters), [data, filters])
  const users = useMemo(() => userOptions(data), [data])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AuditEntry>[]>(() => [
    { id: 'at', header: 'Date And Time', accessorKey: 'at', cell: ({ row }) => formatDateTimeMedium(row.original.at) },
    { id: 'user', header: 'User', accessorKey: 'user' },
    { id: 'role', header: 'Role', accessorKey: 'role' },
    { id: 'group', header: 'Permission Group Used', accessorKey: 'group' },
    { id: 'action', header: 'Action', accessorKey: 'action', cell: ({ row }) => <Badge tone={ACTION_TONE[row.original.action]} dot>{row.original.action}</Badge> },
    { id: 'record', header: 'Record', accessorKey: 'record' },
    { id: 'details', header: 'Details', accessorKey: 'details', cell: ({ row }) => <Text size="sm" tone={row.original.action === 'Refused Request' ? 'danger' : 'default'}>{row.original.details}</Text> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Administration' }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAuditLog"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="audit-log"
        filters={(
          <Row gap={3} wrap align="end">
            <DateRangeField id="dtpAuditPeriod" label="Date Range" value={{ from: filters.from, to: filters.to }} onChange={(range) => { setFilters((current) => ({ ...current, ...range })) }} />
            <Select id="filterAuditUser" label="User" placeholder="All users" options={users} value={filters.user} onChange={(user) => { setFilters((current) => ({ ...current, user })) }} />
            <Select id="filterAuditAction" label="Action Type" placeholder="All actions" options={ACTION_OPTIONS} value={filters.action} onChange={(action) => { setFilters((current) => ({ ...current, action })) }} searchable={false} />
          </Row>
        )}
        emptyTitle="No Audit Rows"
        emptyDescription="Nothing matches these filters."
      />
    </Stack>
  )
  //#endregion
}
