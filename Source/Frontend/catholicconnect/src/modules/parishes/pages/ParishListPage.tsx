import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import type { Parish } from '@app/types/parish'
import { formatDate } from '@app/utilities/dateFormat'
import { ParishStatusBadge } from '../components/ParishStatusBadge'
import { useDeleteParish, useParishList } from '../hooks/useParishes'

export default function ParishListPage() {
  const navigate = useNavigate()
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Parish | null>(null)
  const remove = useDeleteParish()

  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useParishList(query)

  const columns = useMemo<ColumnDef<Parish>[]>(() => [
    {
      accessorKey: 'name',
      header: 'Parish',
      cell: ({ row }) => (
        <Stack gap={0}>
          <Text weight="semibold">{row.original.name}</Text>
          <Text size="xs" tone="muted">{row.original.city}</Text>
        </Stack>
      ),
    },
    { accessorKey: 'diocese', header: 'Diocese' },
    { accessorKey: 'priest', header: 'Pastor' },
    { accessorKey: 'members', header: 'Members', meta: { align: 'right' }, cell: ({ getValue }) => getValue<number>().toLocaleString() },
    { accessorKey: 'status', header: 'Status', cell: ({ row }) => <ParishStatusBadge status={row.original.status} /> },
    { accessorKey: 'foundedOn', header: 'Founded', cell: ({ getValue }) => formatDate(getValue<string>()) },
    actionsColumn<Parish>((parish) => [
      { key: 'view', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(`/parishes/${parish.id}`) } },
      { key: 'edit', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/parishes/${parish.id}/edit`) } },
      { key: 'delete', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(parish) } },
    ]),
  ], [navigate])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: () => { notify.success(`${toDelete.name} was deleted`); setToDelete(null) },
      onError: (e) => { notify.error(errorMessage(e, 'Could not delete the parish.')); setToDelete(null) },
    })
  }

  return (
    <Stack gap={6}>
      <PageHeader
        title="Parishes"
        description="Every parish in your dioceses. Search, sort and export the list, or open a record."
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Parishes' }]}
        actions={<Button startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/parishes/new') }}>Add parish</Button>}
      />
      <Show when={error}>
        <Alert tone="danger" title="Could not load the parishes">{errorMessage(error, 'Try again in a moment.')}</Alert>
      </Show>
      <DataTable
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => row.id}
        loading={isLoading || (isFetching && !data)}
        searchPlaceholder="Search parishes, cities, pastors..."
        exportFileName="parishes"
        onRowClick={(row) => { void navigate(`/parishes/${row.id}`) }}
        emptyTitle="No parishes found"
        emptyDescription="Try a different search, or add the first parish."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        open={toDelete !== null}
        title="Delete parish"
        message={`Delete ${toDelete?.name ?? 'this parish'}? This cannot be undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
}
