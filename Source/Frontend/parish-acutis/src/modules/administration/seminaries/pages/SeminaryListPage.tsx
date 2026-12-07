import { useMemo, useState } from 'react'
import { ArrowRightLeft, Eye, Pencil, Plus, ToggleOff, ToggleOn } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { loadAllSeminaries, useSeminaryList, useSetSeminaryStatus } from '../hooks/useSeminaries'
import type { SeminarySummary } from '../types/Seminary.types'
import { SEMINARY_OWNER_TYPE_OPTIONS, SEMINARY_PATHS, SEMINARY_STATUS_OPTIONS, seminaryOwnerTypeLabel, seminaryStatusLabel, seminaryTypeLabel, toSeminaryListQuery } from '../utils/seminaryUtils'
import SeminaryTransferModal from './partials/SeminaryTransferModal'

const PAGE_TITLE = 'Seminaries'

/**
 * The global seminary master (menu "Seminaries", feature 17): every seminary of every diocese and congregation, paged, sorted and searched
 * on the server, with the owner type and status filters. The column ids are the sort keys the API whitelists (`Name`, `Type`, `OwnerType`,
 * `Owner`, `Diocese`, `Seminarians`, `Status`). A seminary is activated or deactivated, never deleted, and changes owner through a transfer.
 */
export default function SeminaryListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SEMINARY_PATHS.list)
  const setStatus = useSetSeminaryStatus()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [ownerType, setOwnerType] = useState<string | null>(null)
  const [status, setStatusFilter] = useState<string | null>(null)
  const [toToggle, setToToggle] = useState<SeminarySummary | null>(null)
  const [toTransfer, setToTransfer] = useState<SeminarySummary | null>(null)
  //#endregion

  //#region Functions
  const query = toSeminaryListQuery(state, ownerType, status)
  const { data, isLoading, isFetching, error, refetch } = useSeminaryList(query)
  //#endregion

  //#region Handlers
  const handleOwnerTypeChange = (value: string | null) => {
    setOwnerType(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleStatusChange = (value: string | null) => {
    setStatusFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleConfirmStatus = () => {
    if (!toToggle) return
    setStatus.mutate({ id: toToggle.id, isActive: !toToggle.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToToggle(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToToggle(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SeminarySummary>[]>(() => [
    { id: 'Name', header: 'Seminary Name', accessorKey: 'name' },
    { id: 'Type', header: 'Type', accessorFn: (seminary) => seminaryTypeLabel(seminary.seminaryType) },
    { id: 'OwnerType', header: 'Owner Type', accessorFn: (seminary) => seminaryOwnerTypeLabel(seminary.ownerType) },
    { id: 'Owner', header: 'Owner', accessorKey: 'ownerName' },
    { id: 'Diocese', header: 'Located In Diocese', accessorFn: (seminary) => seminary.locatedInDioceseName ?? '' },
    { id: 'Seminarians', header: 'Seminarians', accessorKey: 'seminarianCount' },
    { id: 'admin', header: 'Administrator', accessorFn: (seminary) => seminary.adminName ?? '', enableSorting: false },
    {
      id: 'Status',
      header: 'Status',
      accessorFn: (seminary) => seminaryStatusLabel(seminary.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{seminaryStatusLabel(row.original.isActive)}</Badge>,
    },
    actionsColumn<SeminarySummary>((seminary) => [
      { key: 'edit', id: 'menuItemEditSeminary', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(SEMINARY_PATHS.edit, { state: { id: seminary.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'transfer', id: 'menuItemTransferSeminary', label: 'Transfer Ownership', icon: <Icon as={ArrowRightLeft} />, onSelect: () => { setToTransfer(seminary) } },
            seminary.isActive
              ? { key: 'deactivate', id: 'menuItemDeactivateSeminary', label: 'Deactivate', icon: <Icon as={ToggleOn} />, onSelect: () => { setToToggle(seminary) } }
              : { key: 'activate', id: 'menuItemActivateSeminary', label: 'Activate', icon: <Icon as={ToggleOff} />, onSelect: () => { setToToggle(seminary) } },
          ]
        : []),
    ], (seminary) => seminary.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddSeminary" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(SEMINARY_PATHS.add) }}>Add Seminary</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterOwnerType" label="Owner Type" placeholder="All Owner Types" value={ownerType} options={[...SEMINARY_OWNER_TYPE_OPTIONS]} searchable={false} onChange={handleOwnerTypeChange} />
        <Select id="filterStatus" label="Status" placeholder="All Statuses" value={status} options={[...SEMINARY_STATUS_OPTIONS]} searchable={false} onChange={handleStatusChange} />
      </FilterBar>
      <DataTable
        id="tblSeminaries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="seminaries"
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Seminaries Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first seminary.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllSeminaries(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgSeminaryStatus"
        open={toToggle !== null}
        title={toToggle?.isActive ? 'Deactivate Seminary' : 'Activate Seminary'}
        message={`Are You Sure You Want To ${toToggle?.isActive ? 'Deactivate' : 'Activate'} ${toToggle?.name ?? 'This Seminary'}?`}
        confirmLabel={toToggle?.isActive ? 'Deactivate' : 'Activate'}
        tone={toToggle?.isActive ? 'warning' : 'primary'}
        confirmIcon={<Icon as={toToggle?.isActive ? ToggleOff : ToggleOn} />}
        loading={setStatus.isPending}
        onConfirm={handleConfirmStatus}
        onCancel={() => { setToToggle(null) }}
      />
      <Show when={toTransfer !== null}>
        <SeminaryTransferModal seminaryId={toTransfer?.id ?? 0} seminaryName={toTransfer?.name ?? ''} pageTitle={PAGE_TITLE} onClose={() => { setToTransfer(null) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
