import { useMemo, useState } from 'react'
import { CalendarDays, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useBaseCommunities, useDeleteBaseCommunity } from '../hooks/useBaseCommunities'
import type { BaseCommunityRow } from '../types/BaseCommunity.types'
import { toBaseCommunityQuery } from '../utils/baseCommunityUtils'

const PAGE_TITLE = 'Base Communities'

/**
 * Base Communities (legacy "Base Community Details"): the base communities of the signed-in user's parish, paged, searched (prefix of the name) and sorted on
 * the server (the column ids are the sort keys the API whitelists: `name`, `areaCovered`, `establishedOn`, `status`), with the president and the family count.
 * A community with families is not deleted.
 */
export default function BaseCommunityListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/base-communities')
  const remove = useDeleteBaseCommunity()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<BaseCommunityRow | null>(null)
  const { data, isLoading, isFetching, error } = useBaseCommunities(toBaseCommunityQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BaseCommunityRow>[]>(() => [
    { id: 'name', header: 'Community Name', accessorKey: 'name' },
    { id: 'areaCovered', header: 'Area Covered', accessorKey: 'areaCovered' },
    { id: 'president', header: 'President Name', accessorFn: (row) => row.presidentName ?? '-', enableSorting: false },
    { id: 'establishedOn', header: 'Date Established', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'families', header: 'Families', accessorKey: 'familyCount', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => (
      <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
    ) },
    actionsColumn<BaseCommunityRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditBaseCommunity' : 'menuItemViewBaseCommunity', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-base-community', { state: { id: row.id } }) } },
      { key: 'activities', id: 'menuItemBaseCommunityActivities', label: 'Activities', icon: <Icon as={CalendarDays} />, onSelect: () => { void navigate('/parent-activities', { state: { kind: 'baseCommunity', parentId: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteBaseCommunity', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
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
            <Button id="btnAddBaseCommunity" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-base-community') }}>Add Base Community</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblBaseCommunities"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-base-community', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="base-communities"
        emptyTitle="No Base Communities Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first base community.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteBaseCommunity"
        open={toDelete !== null}
        title="Delete Base Community"
        message="Are you sure to delete this Base Community? This cannot be undone."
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
