import { useMemo, useState, type ReactNode } from 'react'
import { Building2, Church, Globe, KeyRound, Map, Pencil, Plus, ShieldCheck, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useCountryOptions, useDeleteSupportData, useSupportDataList } from '../hooks/useSupportData'
import type { DataAcquisitionNodeId, SupportDataRow } from '../types/DataAcquisition.types'
import { ACUTIS_ROLE_NODE_ID, DATA_ACQUISITION_PATH, ROLE_DETAILS_PATH, STATE_NODE_ID, SUPPORT_NODES, USER_RIGHTS_PATH, firstNodeId, nodeOf, nodeOfKey, toListQuery, toUserRightsTransfer } from '../utils/dataAcquisitionUtils'
import { SupportDataModal } from './partials/SupportDataModal'

const PAGE_TITLE = 'Data Acquisition'

/** The icon of each tab, by node id. */
const NODE_ICONS: Record<number, ReactNode> = { 1: <Icon as={Church} />, 2: <Icon as={Building2} />, 3: <Icon as={Globe} />, 4: <Icon as={Map} />, [ACUTIS_ROLE_NODE_ID]: <Icon as={ShieldCheck} /> }

/** The form the dialog is open for: an add (no id) or an edit of one row. */
interface ModalTarget {
  editId?: number
}

/**
 * Data Acquisition (legacy `/data-acquisition`): five lists shared by the portals: Acutis Role (the roles of this portal, Role API), Diocese Role, Parish Role,
 * Country and State (SupportData API). One list is shown at a time, bound on the server (rule F-14): the sort keys the APIs whitelist are `name` and, for the
 * State list, `country`. The Acutis Role tab follows the rights of Role Details (the Role API checks them), so it is shown only to a role that may read roles. A
 * system role cannot be edited or deleted, and a row in use (a role that accounts have) cannot be deleted; the page disables the actions from the flags the API
 * sends, and the API enforces both again. The "User Rights" action of an Acutis or a Diocese role opens User Rights on that portal and role.
 */
export default function DataAcquisitionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DATA_ACQUISITION_PATH)
  const roleAccess = useFeatureAccess(ROLE_DETAILS_PATH)
  const rightsAccess = useFeatureAccess(USER_RIGHTS_PATH)
  const remove = useDeleteSupportData()
  //#endregion

  //#region States
  const [nodeId, setNodeId] = useState<DataAcquisitionNodeId>(() => firstNodeId(roleAccess.canRead))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [countryFilter, setCountryFilter] = useState<string | null>(null)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<SupportDataRow | null>(null)
  //#endregion

  //#region Functions
  const node = nodeOf(nodeId)
  const isState = nodeId === STATE_NODE_ID
  const isAcutisRole = nodeId === ACUTIS_ROLE_NODE_ID
  const canWrite = isAcutisRole ? roleAccess.canWrite : access.canWrite
  const canOpenRights = node.rightsPortalId !== undefined && rightsAccess.canRead
  const tabs = useMemo(
    () => SUPPORT_NODES.filter((item) => item.id !== ACUTIS_ROLE_NODE_ID || roleAccess.canRead)
      .map((item) => ({ key: String(item.id), id: `tab${toPascalCase(item.label)}`, label: item.label, icon: NODE_ICONS[item.id] })),
    [roleAccess.canRead],
  )
  const countries = useCountryOptions(isState)
  const { data, isLoading, isFetching, error } = useSupportDataList(toListQuery(nodeId, state, countryFilter), !isAcutisRole || roleAccess.canRead)
  //#endregion

  //#region Handlers
  const selectNode = (key: string) => {
    setNodeId(nodeOfKey(key).id)
    setState(INITIAL_TABLE_STATE)
    setCountryFilter(null)
  }

  const selectCountryFilter = (value: string | null) => {
    setCountryFilter(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ nodeId, id: toDelete.id }, {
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
  const columns = useMemo<ColumnDef<SupportDataRow>[]>(() => {
    const rowActions = (row: SupportDataRow): RowActionItem[] => [
      ...(canWrite
        ? [
            { key: 'edit', id: 'menuItemEditSupportData', label: 'Edit', icon: <Icon as={Pencil} />, disabled: row.isSystem, onSelect: () => { setModal({ editId: row.id }) } },
            { key: 'delete', id: 'menuItemDeleteSupportData', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: row.isSystem || row.inUse, onSelect: () => { setToDelete(row) } },
          ]
        : []),
      ...(canOpenRights
        ? [{ key: 'rights', id: 'menuItemUserRights', label: 'User Rights', icon: <Icon as={KeyRound} />, onSelect: () => { void navigate(USER_RIGHTS_PATH, { state: toUserRightsTransfer(node, row) }) } }]
        : []),
    ]
    return [
      { id: 'name', header: node.label, accessorKey: 'name' },
      ...(isState ? [{ id: 'country', header: 'Country', accessorFn: (row: SupportDataRow) => row.countryName ?? '-' }] : []),
      {
        id: 'system',
        header: 'System',
        enableSorting: false,
        accessorFn: (row) => (row.isSystem ? 'Yes' : 'No'),
        cell: ({ row }) => (row.original.isSystem ? <Badge tone="info">System</Badge> : '-'),
      },
      {
        id: 'inUse',
        header: 'In Use',
        enableSorting: false,
        accessorFn: (row) => (row.inUse ? 'Yes' : 'No'),
        cell: ({ row }) => (row.original.inUse ? <Badge tone="warning">In Use</Badge> : '-'),
      },
      ...(canWrite || canOpenRights ? [actionsColumn<SupportDataRow>(rowActions)] : []),
    ]
  }, [node, isState, canWrite, canOpenRights, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={canWrite}>
            <Button id="btnAddSupportData" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>{`Add ${node.label}`}</Button>
          </Show>
        }
      />
      <ButtonNavbar id="navDataAcquisition" ariaLabel="Choose List" items={tabs} value={String(nodeId)} onChange={selectNode} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isState}>
        <FilterBar>
          <Select
            id="filterCountry"
            label="Filter By Country"
            placeholder="All Countries"
            value={countryFilter}
            loading={countries.isLoading}
            options={(countries.data ?? []).map((country) => ({ value: String(country.id), label: country.name }))}
            onChange={selectCountryFilter}
          />
        </FilterBar>
      </Show>
      <DataTable
        id="tblSupportData"
        key={nodeId}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        emptyTitle={`No ${node.label} Found`}
        emptyDescription={canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SupportDataModal node={node} open={modal !== null} editId={modal?.editId} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteSupportData"
        open={toDelete !== null}
        title={`Delete ${node.label}`}
        message={isAcutisRole ? 'Are you sure to delete this Role? Its menu rights are deleted too. This cannot be undone.' : `Are you sure to delete this ${node.label}? This cannot be undone.`}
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
