import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { ParishQuery, ParishSummary } from '@app/types/parish'
import { useParishList } from '../hooks/useParishes'

/**
 * The parishes of one vicariate (the legacy "Parish Details" panel of the vicariate edit page), bound on the server. A row opens the parish
 * and its Save or Cancel returns to the vicariate, as the legacy page did. Deleted parishes are never listed and parishes without a pastor
 * are (the legacy grid did the opposite).
 */
export function VicariateParishGrid({ vicariateId, title }: { vicariateId: number; title: string }) {
  const navigate = useNavigate()
  const access = useFeatureAccess('/parishes')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: ParishQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    vicariateId,
  }
  const { data, isLoading, isFetching, error } = useParishList(query, access.canRead)

  const columns = useMemo<ColumnDef<ParishSummary>[]>(() => [
    { accessorKey: 'name', header: 'Parish Name' },
    { accessorKey: 'code', header: 'Parish Id' },
    { accessorKey: 'pastorName', header: 'Pastor Name', cell: ({ getValue }) => getValue<string | null>() ?? '-' },
    { accessorKey: 'city', header: 'City' },
  ], [])

  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        onRowClick={access.canWrite ? (row) => { void navigate(`/parishes/${String(row.id)}/edit`, { state: { returnTo: `/vicariates/${String(vicariateId)}/edit` } }) } : undefined}
        emptyTitle="No parishes"
        emptyDescription="No parish belongs to this vicariate yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
}
