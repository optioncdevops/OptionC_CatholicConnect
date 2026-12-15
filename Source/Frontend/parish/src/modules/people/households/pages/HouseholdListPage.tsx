import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Power, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteHousehold, useHouseholdList, useSetHouseholdStatus } from '../hooks/useHouseholds'
import type { HouseholdRow } from '../types/Household.types'
import { canRetireHousehold, HOUSEHOLD_STATUS_FILTERS, householdStatusLabel, householdStatusTone, toHouseholdQuery } from '../utils/householdUtils'

const PAGE_TITLE = 'Households'

/**
 * Households (`/households`, menu "Households" under People, feature 303, phase 16 step D): the households of the signed-in user's parish, paged, searched
 * (anywhere in the reference, name, head, address, city and state) and sorted on the server (the column ids are the sort keys the API
 * whitelists), with a status filter. A household with families cannot be deleted or deactivated (Delete and Deactivate show only without families, owner
 * request 2026-12-14) and an inactive one cannot be changed until it is activated again (the API refuses both with its message).
 */
export default function HouseholdListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/households')
  const remove = useDeleteHousehold()
  const setStatus = useSetHouseholdStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [statusFilter, setStatusFilter] = useState('')
  const [toDelete, setToDelete] = useState<HouseholdRow | null>(null)
  const [toToggle, setToToggle] = useState<HouseholdRow | null>(null)
  const { data, isLoading, isFetching, error } = useHouseholdList(toHouseholdQuery(state, statusFilter))
  //#endregion

  //#region Handlers
  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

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

  const confirmToggle = () => {
    if (!toToggle) return
    setStatus.mutate({ householdId: toToggle.id, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<HouseholdRow>[]>(() => [
    { id: 'code', header: 'Ref', accessorKey: 'code' },
    { id: 'name', header: 'Household Name', accessorKey: 'name' },
    { id: 'headName', header: 'Head Of Household', accessorFn: (row) => row.headName ?? '-' },
    { id: 'familyCount', header: 'No. Of Families', accessorKey: 'familyCount', meta: { align: 'right' } },
    { id: 'memberCount', header: 'No. Of Members', accessorKey: 'memberCount', meta: { align: 'right' } },
    { id: 'addressLine1', header: 'Street Address', accessorKey: 'addressLine1' },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'stateName', header: 'State', accessorFn: (row) => row.stateName ?? '-' },
    { id: 'isActive', header: 'Status', accessorFn: (row) => householdStatusLabel(row.isActive), cell: ({ row }) => <Badge tone={householdStatusTone(row.original.isActive)} dot>{householdStatusLabel(row.original.isActive)}</Badge> },
    actionsColumn<HouseholdRow>((row) => [
      { key: 'view', id: 'menuItemViewHousehold', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/household-details', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [
            ...(row.isActive ? [{ key: 'edit', id: 'menuItemEditHousehold', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-household', { state: { id: row.id } }) } }] : []),
            ...(!row.isActive || canRetireHousehold(row.familyCount) ? [{ key: 'status', id: row.isActive ? 'menuItemDeactivateHousehold' : 'menuItemActivateHousehold', label: row.isActive ? 'Deactivate' : 'Activate', icon: <Icon as={Power} />, onSelect: () => { setToToggle(row) } }] : []),
            ...(canRetireHousehold(row.familyCount) ? [{ key: 'delete', id: 'menuItemDeleteHousehold', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
          ]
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
            <Button id="btnAddHousehold" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-household') }}>Add Household</Button>
          </Show>
        }
      />
      <FilterBar>
        <Select id="filterHouseholdStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={HOUSEHOLD_STATUS_FILTERS} onChange={selectStatus} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblHouseholds"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/household-details', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="households"
        emptyTitle="No Households Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first household.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteHousehold"
        open={toDelete !== null}
        title="Delete Household"
        message={toDelete ? `${toDelete.name} will be deleted. Only a household without families can be deleted; its history is kept.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <ConfirmDialog
        id="dlgToggleHousehold"
        open={toToggle !== null}
        title={toToggle?.isActive === false ? 'Activate Household' : 'Deactivate Household'}
        message={toToggle ? (toToggle.isActive ? `${toToggle.name} will be deactivated. It cannot be changed until it is activated again.` : `${toToggle.name} will be activated again.`) : ''}
        confirmLabel={toToggle?.isActive === false ? 'Activate' : 'Deactivate'}
        tone={toToggle?.isActive === false ? 'primary' : 'warning'}
        loading={setStatus.isPending}
        onConfirm={confirmToggle}
        onCancel={() => { setToToggle(null) }}
      />
    </Stack>
  )
  //#endregion
}
