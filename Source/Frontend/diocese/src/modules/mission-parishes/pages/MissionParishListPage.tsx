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
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMissionParish, useMissionParishList, useMissionParishOptions } from '../hooks/useMissionParishes'
import type { MissionParishSummary } from '../types/MissionParish.types'
import { MISSION_PARISH_PATHS, toMissionParishQuery, toSelectOptions } from '../utils/missionParishUtils'

const PAGE_TITLE = 'Mission Parish Details'

/**
 * The mission parishes of the diocese (legacy `/sub-parish-details`): paged, sorted and searched on the server, with the legacy "Parish"
 * filter (applied at once, so the separate Filter button is gone).
 */
export default function MissionParishListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(MISSION_PARISH_PATHS.list)
  const remove = useDeleteMissionParish()
  const options = useMissionParishOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [mainParishId, setMainParishId] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<MissionParishSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useMissionParishList(toMissionParishQuery(state, mainParishId))
  //#endregion

  //#region Handlers
  const handleFilterByParish = (value: string | null) => {
    setMainParishId(value)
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
  const columns = useMemo<ColumnDef<MissionParishSummary>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'mainParishName', header: 'Parish', accessorKey: 'mainParishName' },
    { id: 'patron', header: 'Patron', accessorKey: 'patron' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (mission) => formatDate(mission.establishedOn) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    actionsColumn<MissionParishSummary>((mission) => access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditMissionParish', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MISSION_PARISH_PATHS.edit, { state: { id: mission.id } }) } },
          { key: 'delete', id: 'menuItemDeleteMissionParish', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(mission) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewMissionParish', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(MISSION_PARISH_PATHS.edit, { state: { id: mission.id } }) } },
        ], (mission) => mission.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddMissionParish" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MISSION_PARISH_PATHS.add) }}>Add Mission Parish</Button> : undefined}
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterParish" label="Parish" placeholder="All" clearable searchable options={toSelectOptions(options.data?.parishes ?? [])} value={mainParishId} onChange={handleFilterByParish} loading={options.isLoading} />
      </FilterBar>
      <DataTable
        id="tblMissionParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        exportFileName="mission-parish-details"
        onRowClick={(row) => { void navigate(MISSION_PARISH_PATHS.edit, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Mission Parishes Found"
        emptyDescription={access.canWrite ? 'Try a different search or parish, or add the first mission parish.' : 'Try a different search or parish.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteMissionParish"
        open={toDelete !== null}
        title="Delete Mission Parish"
        message={`Delete ${toDelete?.name ?? 'This Mission Parish'}? This Cannot Be Undone.`}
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
