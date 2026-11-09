import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { ParishQuery, ParishSummary } from '@app/types/parish'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteParish, useParishList } from '../hooks/useParishes'

const PAGE_TITLE = 'Parish Details'

/** The parishes of the diocese (legacy `/parish-details`): paged, sorted and searched on the server; View opens the profile. */
export default function ParishListPage() {
  const navigate = useNavigate()
  const access = useFeatureAccess('/parishes')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ParishSummary | null>(null)
  const remove = useDeleteParish()

  const query: ParishQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useParishList(query)

  const columns = useMemo<ColumnDef<ParishSummary>[]>(() => [
    { accessorKey: 'code', header: 'Id' },
    { accessorKey: 'name', header: 'Name' },
    { accessorKey: 'patron', header: 'Patron' },
    { accessorKey: 'vicariateName', header: 'Vicariate Name', cell: ({ getValue }) => getValue<string | null>() ?? '-' },
    { accessorKey: 'establishedOn', header: 'Establishment Date', cell: ({ getValue }) => formatDate(getValue<string>()) },
    { accessorKey: 'pastorName', header: 'Pastor', cell: ({ getValue }) => getValue<string | null>() ?? '-' },
    { accessorKey: 'city', header: 'City' },
    { accessorKey: 'mobile', header: 'Mobile Number', enableSorting: false },
    actionsColumn<ParishSummary>((parish) => [
      { key: 'view', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(`/parishes/${String(parish.id)}`) } },
      ...(access.canWrite
        ? [
            { key: 'edit', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/parishes/${String(parish.id)}/edit`) } },
            { key: 'delete', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(parish) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }

  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        description="The parishes of your diocese. Search, sort and export the list, or open a parish profile."
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: PAGE_TITLE }]}
        actions={access.canWrite ? <Button startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/parishes/new') }}>Add Parish</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        exportFileName="parish-details"
        onRowClick={(row) => { void navigate(`/parishes/${String(row.id)}`) }}
        emptyTitle="No parishes found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first parish.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        open={toDelete !== null}
        title="Delete Parish"
        message={`Delete ${toDelete?.name ?? 'this parish'}? Its administrator login is closed as well. This cannot be undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
}
