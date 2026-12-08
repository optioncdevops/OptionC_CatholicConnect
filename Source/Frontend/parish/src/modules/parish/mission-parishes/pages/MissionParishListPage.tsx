import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMissionParish, useMissionParishList } from '../hooks/useMissionParishes'
import type { MissionParishRow } from '../types/MissionParish.types'
import { toMissionParishQuery } from '../utils/missionParishUtils'

const PAGE_TITLE = 'Mission Parishes'

/**
 * Mission Parishes (legacy `sub-parish-details`): the mission parishes of the signed-in user's parish, paged, searched (prefix of the name or id) and
 * sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`, `patron`, `establishedOn`, `city`). A mission parish
 * with users attached cannot be deleted (the API refuses it with its message).
 */
export default function MissionParishListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/mission-parishes')
  const remove = useDeleteMissionParish()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<MissionParishRow | null>(null)
  const { data, isLoading, isFetching, error } = useMissionParishList(toMissionParishQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MissionParishRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Mission Parish', accessorKey: 'name' },
    { id: 'patron', header: 'Patron', accessorKey: 'patron' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    actionsColumn<MissionParishRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditMissionParish' : 'menuItemViewMissionParish', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-mission-parish', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteMissionParish', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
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
          <Show when={access.canWrite}>
            <Button id="btnAddMissionParish" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-mission-parish') }}>Add Mission Parish</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMissionParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-mission-parish', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="mission-parishes"
        emptyTitle="No Mission Parishes Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first mission parish.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteMissionParish"
        open={toDelete !== null}
        title="Delete Mission Parish"
        message="Are you sure to delete this Mission Parish? This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
