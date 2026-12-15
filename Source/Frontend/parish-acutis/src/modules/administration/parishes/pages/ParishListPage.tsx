import { useCallback, useMemo, useState } from 'react'
import { LogIn, Pencil, Plus, Trash2, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllParishes, useCreateParishLoginTransfer, useDeleteParish, useParishList, useParishOptions } from '../hooks/useParishes'
import type { ParishListQuery, ParishSummary } from '../types/Parish.types'
import { PARISH_CUSTOMERS_TYPE_OPTIONS, PARISH_DEFAULT_CUSTOMERS_TYPE, PARISH_PATHS, parishAddress, isParishInactive, parishCustomersTypeLabel, parishStatusLabel, toAutoLoginUrl } from '../utils/parishUtils'

const PAGE_TITLE = 'Parish Details'

/**
 * The parishes of every diocese: paged, sorted and searched on the server, with a diocese filter and a Customers Type filter. The column ids are the sort keys the API
 * whitelists (`name`, `code`, `dioceseName`, `parishPriest`, `customersType`, `startedOn`, `establishedOn`, `mobile`, `address`, `email`, `status`); the other columns are not sortable. Only main parishes are
 * listed (mission parishes belong to the Diocese portal, each row shows their count). A parish that other records refer to cannot be deleted.
 */
export default function ParishListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PARISH_PATHS.list)
  const remove = useDeleteParish()
  const signIn = useCreateParishLoginTransfer()
  const options = useParishOptions()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dioceseId, setDioceseId] = useState<string | null>(null)
  // The Category filter starts on Active Parish (owner request); a cleared select shows every category.
  const [customersType, setCustomersType] = useState<string | null>(PARISH_DEFAULT_CUSTOMERS_TYPE)
  const [deleteId, setDeleteId] = useState<number | null>(null)
  // The server data follows the table state and the diocese and Customers Type filters (the query key holds the whole query).
  const query: ParishListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    dioceseId: toPositiveInt(dioceseId),
    customersType: toPositiveInt(customersType),
  }
  const { data, isLoading, isFetching, error } = useParishList(query)
  //#endregion

  //#region Handlers
  const handleDioceseChange = (value: string | null) => {
    setDioceseId(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleCustomersTypeChange = (value: string | null) => {
    setCustomersType(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  /** Sign in as the administrator of the parish: the API makes a single-use transfer and the Parish portal opens in a new tab (no toast: the tab is the feedback). */
  const createTransfer = signIn.mutate
  const handleSignIn = useCallback((id: number) => {
    createTransfer(id, {
      onSuccess: (result) => { openInNewTab(toAutoLoginUrl(result.data)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [createTransfer])

  const handleConfirmDelete = () => {
    if (deleteId === null) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(deleteId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setDeleteId(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeleteId(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishSummary>[]>(() => [
    { id: 'code', header: 'Parish Code', accessorKey: 'code' },
    {
      id: 'name',
      header: 'Parish',
      accessorKey: 'name',
      cell: ({ row }) => <Button id={`lnkParishUsers${String(row.original.id)}`} variant="ghost" size="sm" onClick={() => { void navigate(PARISH_PATHS.users, { state: { id: row.original.id } }) }}>{row.original.name}</Button>,
    },
    { id: 'dioceseName', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'startedOn', header: 'Start Date', accessorFn: (parish) => formatDate(parish.startedOn) },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (parish) => formatDate(parish.establishedOn) },
    { id: 'parishPriest', header: 'Parish Priest', accessorFn: (parish) => parish.parishPriest ?? '' },
    { id: 'customersType', header: 'Category', accessorFn: (parish) => parishCustomersTypeLabel(parish.customersType) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile' },
    { id: 'address', header: 'Address', accessorFn: parishAddress },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (parish) => parishStatusLabel(parish.customersType),
      cell: ({ row }) => <Badge tone={isParishInactive(row.original.customersType) ? 'warning' : 'success'} dot>{parishStatusLabel(row.original.customersType)}</Badge>,
    },
    { id: 'missionParishCount', header: 'Mission Parishes', accessorKey: 'missionParishCount', enableSorting: false },
    actionsColumn<ParishSummary>((parish) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditParish' : 'menuItemViewParish', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(PARISH_PATHS.edit, { state: { id: parish.id } }) } },
      { key: 'users', id: 'menuItemParishUsers', label: 'Users', icon: <Icon as={Users} />, onSelect: () => { void navigate(PARISH_PATHS.users, { state: { id: parish.id } }) } },
      ...(access.canWrite
        ? [{ key: 'signIn', id: 'menuItemSignInParish', label: 'Sign In', icon: <Icon as={LogIn} />, disabled: signIn.isPending, onSelect: () => { handleSignIn(parish.id) } }]
        : []),
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteParish', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: parish.inUse, onSelect: () => { setDeleteId(parish.id) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, handleSignIn, signIn.isPending])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddParish" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(PARISH_PATHS.add) }}>Add Parish</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterDiocese"
          label="Diocese"
          placeholder="All Dioceses"
          value={dioceseId}
          loading={options.isLoading}
          options={(options.data?.dioceses ?? []).map((diocese) => ({ value: String(diocese.dioceseId), label: diocese.dioceseName }))}
          onChange={handleDioceseChange}
        />
        <Select
          id="filterCustomersType"
          label="Category"
          placeholder="All Categories"
          value={customersType}
          options={PARISH_CUSTOMERS_TYPE_OPTIONS.map((option) => ({ value: option.value, label: option.label }))}
          onChange={handleCustomersTypeChange}
        />
      </FilterBar>
      <DataTable
        id="tblParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="parish-details"
        emptyTitle="No Parishes Found"
        emptyDescription={access.canWrite ? 'Try a different search or diocese, or add the first parish.' : 'Try a different search or diocese.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllParishes(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgDeleteParish"
        open={deleteId !== null}
        title="Delete Parish"
        message="Are you sure to delete this Parish? Its administrator account is deleted too. This cannot be undone."
        recordName={data?.items.find((row) => row.id === deleteId)?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setDeleteId(null) }}
      />
    </Stack>
  )
  //#endregion
}
