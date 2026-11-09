import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { MissionParishQuery, MissionParishSummary } from '@app/types/missionParish'
import { formatDate } from '@app/utilities/dateFormat'
import { asOptions } from '@modules/parishes/hooks/usePlaceOptions'
import { useDeleteMissionParish, useMissionParishList, useMissionParishOptions } from '../hooks/useMissionParishes'

const PAGE_TITLE = 'Mission Parish Details'

/**
 * The mission parishes of the diocese (legacy `/sub-parish-details`): paged, sorted and searched on the server, with the legacy "Parish"
 * filter (applied at once, so the separate Filter button is gone).
 */
export default function MissionParishListPage() {
  const navigate = useNavigate()
  const access = useFeatureAccess('/mission-parishes')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [mainParishId, setMainParishId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<MissionParishSummary | null>(null)
  const remove = useDeleteMissionParish()
  const options = useMissionParishOptions()

  const query: MissionParishQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    mainParishId: mainParishId ? Number(mainParishId) : undefined,
  }
  const { data, isLoading, isFetching, error } = useMissionParishList(query)

  const columns = useMemo<ColumnDef<MissionParishSummary>[]>(() => [
    { accessorKey: 'code', header: 'Id' },
    { accessorKey: 'name', header: 'Name' },
    { accessorKey: 'mainParishName', header: 'Parish' },
    { accessorKey: 'patron', header: 'Patron' },
    { accessorKey: 'establishedOn', header: 'Establishment Date', cell: ({ getValue }) => formatDate(getValue<string>()) },
    { accessorKey: 'mobile', header: 'Mobile Number', enableSorting: false },
    ...(access.canWrite
      ? [actionsColumn<MissionParishSummary>((mission) => [
          { key: 'edit', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/mission-parishes/${String(mission.id)}/edit`) } },
          { key: 'delete', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(mission) } },
        ])]
      : []),
  ], [navigate, access.canWrite])

  const filterByParish = (value: string | null) => {
    setMainParishId(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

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
        description="The mission parishes of your diocese. Filter by parish, search, sort and export the list."
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: PAGE_TITLE }]}
        actions={access.canWrite ? <Button startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/mission-parishes/new') }}>Add Mission Parish</Button> : undefined}
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <DataTable
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        exportFileName="mission-parish-details"
        toolbarActions={<Select label="Parish" placeholder="All" clearable searchable options={asOptions(options.data?.parishes ?? [])} value={mainParishId} onChange={filterByParish} loading={options.isLoading} />}
        onRowClick={access.canWrite ? (row) => { void navigate(`/mission-parishes/${String(row.id)}/edit`) } : undefined}
        emptyTitle="No mission parishes found"
        emptyDescription={access.canWrite ? 'Try a different search or parish, or add the first mission parish.' : 'Try a different search or parish.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        open={toDelete !== null}
        title="Delete Mission Parish"
        message={`Delete ${toDelete?.name ?? 'this mission parish'}? This cannot be undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
}
