import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useClusterList, useClusterOptions, useDeleteCluster } from '../hooks/useClusters'
import type { ClusterSummary } from '../types/Cluster.types'
import { CLUSTER_PATHS, toClusterQuery, toParishFilterOptions } from '../utils/clusterUtils'

const PAGE_TITLE = 'Cluster Details'

/**
 * The clusters of the diocese: groups of two or more parishes around a main parish, paged, sorted and searched on the server, with a Parish filter
 * (the cluster that holds the chosen parish).
 */
export default function ClusterListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CLUSTER_PATHS.list)
  const remove = useDeleteCluster()
  const options = useClusterOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [parishId, setParishId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<ClusterSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useClusterList(toClusterQuery(state, parishId))
  //#endregion

  //#region Handlers
  const handleFilterByParish = (value: string | null) => {
    setParishId(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ClusterSummary>[]>(() => [
    { id: 'code', header: 'Cluster Id', accessorKey: 'code' },
    { id: 'name', header: 'Cluster Name', accessorKey: 'name' },
    { id: 'mainParishName', header: 'Main Parish', accessorKey: 'mainParishName' },
    { id: 'parishNames', header: 'Parishes', accessorFn: (cluster) => cluster.parishNames ?? '', enableSorting: false },
    { id: 'parishCount', header: 'Number Of Parishes', accessorKey: 'parishCount' },
    { id: 'priestName', header: 'Parish Priest', accessorFn: (cluster) => cluster.priestName ?? '', enableSorting: false },
    actionsColumn<ClusterSummary>((cluster) => access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditCluster', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(CLUSTER_PATHS.edit, { state: { id: cluster.id } }) } },
          { key: 'delete', id: 'menuItemDeleteCluster', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(cluster) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewCluster', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(CLUSTER_PATHS.edit, { state: { id: cluster.id } }) } },
        ], (cluster) => cluster.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddCluster" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(CLUSTER_PATHS.add) }}>Add Cluster</Button> : undefined}
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterParish" label="Parish" placeholder="All" clearable searchable options={toParishFilterOptions(options.data?.parishes ?? [])} value={parishId} onChange={handleFilterByParish} loading={options.isLoading} />
      </FilterBar>
      <DataTable
        id="tblClusters"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="cluster-details"
        onRowClick={(row) => { void navigate(CLUSTER_PATHS.edit, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Clusters Found"
        emptyDescription={access.canWrite ? 'Try a different search or parish, or add the first cluster.' : 'Try a different search or parish.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteCluster"
        open={toDelete !== null}
        title="Delete Cluster"
        message="Are you sure to delete this cluster? Its parishes are free again. This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
