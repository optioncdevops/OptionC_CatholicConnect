import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { VicariateSummary } from '@app/types/vicariate'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteVicariate, useVicariateList } from '../hooks/useVicariates'

const PAGE_TITLE = 'Vicariate Details'

/** The vicariates of the diocese (legacy `/vicariate-details`): paged, sorted and searched on the server. */
export default function VicariateListPage() {
  const navigate = useNavigate()
  const access = useFeatureAccess('/vicariates')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<VicariateSummary | null>(null)
  const remove = useDeleteVicariate()

  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useVicariateList(query)

  const columns = useMemo<ColumnDef<VicariateSummary>[]>(() => [
    { accessorKey: 'code', header: 'Id' },
    { accessorKey: 'name', header: 'Name' },
    { accessorKey: 'vicarName', header: 'Vicar General', cell: ({ getValue }) => getValue<string | null>() ?? '-' },
    { accessorKey: 'establishedOn', header: 'Establishment Date', cell: ({ getValue }) => formatDate(getValue<string>()) },
    { accessorKey: 'email', header: 'Email' },
    ...(access.canWrite
      ? [actionsColumn<VicariateSummary>((vicariate) => [
          { key: 'edit', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/vicariates/${String(vicariate.id)}/edit`) } },
          { key: 'delete', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(vicariate) } },
        ])]
      : []),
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
        description="The vicariates of your diocese. Search, sort and export the list, or open a record."
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: PAGE_TITLE }]}
        actions={access.canWrite ? <Button startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/vicariates/new') }}>Add Vicariate</Button> : undefined}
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
        exportFileName="vicariate-details"
        onRowClick={access.canWrite ? (row) => { void navigate(`/vicariates/${String(row.id)}/edit`) } : undefined}
        emptyTitle="No vicariates found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first vicariate.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        open={toDelete !== null}
        title="Delete Vicariate"
        message={`Delete ${toDelete?.name ?? 'this vicariate'}? This cannot be undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
}
