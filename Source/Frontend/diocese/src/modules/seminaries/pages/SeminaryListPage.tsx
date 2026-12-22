import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, ToggleOff, ToggleOn } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSeminaryList, useSetSeminaryStatus } from '../hooks/useSeminaries'
import type { SeminaryListRow } from '../types/Seminary.types'
import { SEMINARY_PATHS, seminaryStatusLabel, seminaryTypeLabel, toSeminaryQuery } from '../utils/seminaryUtils'

const PAGE_TITLE = 'Seminaries'

/** The seminaries the diocese owns and those standing in it (URD 7.1): paged, sorted and searched on the server; a seminary is activated or deactivated, never deleted. */
export default function SeminaryListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SEMINARY_PATHS.list)
  const setStatus = useSetSeminaryStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toToggle, setToToggle] = useState<SeminaryListRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useSeminaryList(toSeminaryQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmStatus = () => {
    if (!toToggle) return
    setStatus.mutate({ id: toToggle.id, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SeminaryListRow>[]>(() => [
    { id: 'Name', header: 'Seminary Name', accessorKey: 'name' },
    { id: 'Type', header: 'Seminary Type', accessorFn: (seminary) => seminaryTypeLabel(seminary.seminaryType) },
    { id: 'City', header: 'City', accessorKey: 'city' },
    { id: 'locatedIn', header: 'Located In Diocese', accessorFn: (seminary) => seminary.locatedInDioceseName ?? '', enableSorting: false },
    { id: 'owner', header: 'Owner', accessorKey: 'ownerName', enableSorting: false },
    { id: 'Seminarians', header: 'Seminarians', accessorKey: 'seminarianCount' },
    { id: 'admin', header: 'Seminary Admin', accessorKey: 'adminName', enableSorting: false },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (seminary) => seminaryStatusLabel(seminary.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{seminaryStatusLabel(row.original.isActive)}</Badge>,
    },
    actionsColumn<SeminaryListRow>((seminary) => access.canWrite && seminary.isOwned
      ? [
          { key: 'edit', id: 'menuItemEditSeminary', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(SEMINARY_PATHS.edit, { state: { id: seminary.id } }) } },
          seminary.isActive
            ? { key: 'deactivate', id: 'menuItemDeactivateSeminary', label: 'Deactivate', icon: <Icon as={ToggleOn} />, onSelect: () => { setToToggle(seminary) } }
            : { key: 'activate', id: 'menuItemActivateSeminary', label: 'Activate', icon: <Icon as={ToggleOff} />, onSelect: () => { setToToggle(seminary) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewSeminary', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(SEMINARY_PATHS.edit, { state: { id: seminary.id } }) } },
        ], (seminary) => seminary.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddSeminary" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(SEMINARY_PATHS.add) }}>Add Seminary</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSeminaries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="seminaries"
        onRowClick={(row) => { void navigate(SEMINARY_PATHS.edit, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Seminaries Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first seminary.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgSeminaryStatus"
        open={toToggle !== null}
        title={toToggle?.isActive ? 'Deactivate Seminary' : 'Activate Seminary'}
        message={toToggle?.isActive ? 'Are you sure to deactivate this Seminary?' : 'Are you sure to activate this Seminary?'}
        recordName={toToggle?.name}
        confirmLabel={toToggle?.isActive ? 'Deactivate' : 'Activate'}
        tone={toToggle?.isActive ? 'warning' : 'success'}
        confirmIcon={<Icon as={toToggle?.isActive ? ToggleOff : ToggleOn} />}
        loading={setStatus.isPending}
        onConfirm={handleConfirmStatus}
        onCancel={() => { setToToggle(null) }}
      />
    </Stack>
  )
  //#endregion
}
