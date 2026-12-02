import { useMemo, useState, type ReactNode } from 'react'
import { Building2, Church, Globe, Map, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useCountryOptions, useDeleteSupportData, useSupportDataList } from '../hooks/useSupportData'
import type { SupportDataNodeId, SupportDataRow } from '../types/DataAcquisition.types'
import { DEFAULT_NODE, STATE_NODE_ID, SUPPORT_NODES, nodeOf, nodeOfKey, toSupportDataQuery } from '../utils/dataAcquisitionUtils'
import { SupportDataModal } from './partials/SupportDataModal'

const PAGE_TITLE = 'Data Acquisition'

/** The node picker items: the key is the node id as text (the button keys are strings), the id is `tab` plus the label (`tabDioceseRole`). */
const NODE_ICONS: Record<number, ReactNode> = { 1: <Icon as={Church} />, 2: <Icon as={Building2} />, 3: <Icon as={Globe} />, 4: <Icon as={Map} /> }
const TABS = SUPPORT_NODES.map((node) => ({ key: String(node.id), id: `tab${toPascalCase(node.label)}`, label: node.label, icon: NODE_ICONS[node.id] }))

/** The form the dialog is open for: an add (no id) or an edit of one row. */
interface ModalTarget {
  editId?: number
}

/**
 * Data Acquisition (legacy `/data-acquisition`): four fixed lists (Diocese Role, Parish Role, Country, State) shared by the portals. One list is
 * shown at a time, bound on the server (rule F-14): the sort keys the API whitelists are `name` and, for the State list, `country`. A system role
 * cannot be edited or deleted, and a row in use cannot be deleted; the page disables the actions from the flags the API sends, and the API
 * enforces both again.
 */
export default function DataAcquisitionListPage() {
  //#region Hooks
  const access = useFeatureAccess('/data-acquisition')
  const remove = useDeleteSupportData()
  //#endregion

  //#region States
  const [nodeId, setNodeId] = useState<SupportDataNodeId>(DEFAULT_NODE.id)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [countryFilter, setCountryFilter] = useState<string | null>(null)
  const [modal, setModal] = useState<ModalTarget | null>(null)
  const [toDelete, setToDelete] = useState<SupportDataRow | null>(null)
  //#endregion

  //#region Functions
  const node = nodeOf(nodeId)
  const isState = nodeId === STATE_NODE_ID
  const countries = useCountryOptions(isState)
  const { data, isLoading, isFetching, error } = useSupportDataList(toSupportDataQuery(nodeId, state, countryFilter))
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
    remove.mutate({ supportDataId: nodeId, id: toDelete.id }, {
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
  const columns = useMemo<ColumnDef<SupportDataRow>[]>(() => [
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
    ...(access.canWrite
      ? [actionsColumn<SupportDataRow>((row) => [
          { key: 'edit', id: 'menuItemEditSupportData', label: 'Edit', icon: <Icon as={Pencil} />, disabled: row.isSystem, onSelect: () => { setModal({ editId: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteSupportData', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', disabled: row.isSystem || row.inUse, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [node.label, isState, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSupportData" startIcon={<Icon as={Plus} />} onClick={() => { setModal({}) }}>{`Add ${node.label}`}</Button>
          </Show>
        }
      />
      <ButtonNavbar id="navDataAcquisition" ariaLabel="Choose List" items={TABS} value={String(nodeId)} onChange={selectNode} />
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
        emptyDescription={access.canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <SupportDataModal node={node} open={modal !== null} editId={modal?.editId} pageTitle={PAGE_TITLE} onClose={() => { setModal(null) }} />
      <ConfirmDialog
        id="dlgDeleteSupportData"
        open={toDelete !== null}
        title={`Delete ${node.label}`}
        message={`This ${node.label} Will Be Deleted. This Cannot Be Undone.`}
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
