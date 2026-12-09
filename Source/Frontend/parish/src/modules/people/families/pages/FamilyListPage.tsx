import { useMemo, useState } from 'react'
import { ArrowRightLeft, ClipboardList, History, Pencil, Plus, SlidersHorizontal, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteFamily, useFamilyList } from '../hooks/useFamilies'
import type { FamilyRow } from '../types/Family.types'
import { familyStatusTone, toFamilyQuery } from '../utils/familyUtils'
import { TransferFamilyDialog } from './partials/TransferFamilyDialog'

const PAGE_TITLE = 'Families'

/**
 * Families (legacy `families`): the families of the signed-in user's parish, paged, searched (prefix of the id or name) and sorted on the server
 * (the column ids are the sort keys the API whitelists: `code`, `name`, `headName`, `registeredOn`, `status`). A family with live members cannot
 * be deleted (the API refuses it with its message). Request Transfer (with Read/Write on Family Transfers, phase 16 step E) asks to move an active family
 * to a parish of any diocese; the family moves when the destination parish accepts the request.
 */
export default function FamilyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/families')
  const transferAccess = useFeatureAccess('/family-transfers')
  const remove = useDeleteFamily()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<FamilyRow | null>(null)
  const [toTransfer, setToTransfer] = useState<FamilyRow | null>(null)
  const { data, isLoading, isFetching, error } = useFamilyList(toFamilyQuery(state))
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
  const columns = useMemo<ColumnDef<FamilyRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'headName', header: 'Head', accessorFn: (row) => (row.headName === '' ? '-' : row.headName) },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'homePhone', header: 'Home Phone', accessorKey: 'homePhone', enableSorting: false },
    { id: 'registeredOn', header: 'Registered On', accessorFn: (row) => formatDate(row.registeredOn) },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={familyStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
    actionsColumn<FamilyRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditFamily' : 'menuItemViewFamily', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-family', { state: { id: row.id } }) } },
      { key: 'history', id: 'menuItemFamilyHistory', label: 'History', icon: <Icon as={History} />, onSelect: () => { void navigate('/family-history', { state: { id: row.id } }) } },
      ...(transferAccess.canWrite && row.isActive
        ? [{ key: 'transfer', id: 'menuItemTransferFamily', label: 'Request Transfer', icon: <Icon as={ArrowRightLeft} />, onSelect: () => { setToTransfer(row) } }]
        : []),
      ...(access.canWrite
        ? [
            { key: 'delete', id: 'menuItemDeleteFamily', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, transferAccess.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnFamilyHeadReport" variant="outline" startIcon={<Icon as={ClipboardList} />} onClick={() => { void navigate('/family-head-report') }}>Head Of Family Report</Button>
            <Show when={access.canWrite}>
              <Button id="btnImportFamilies" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-families') }}>Import</Button>
              <Button id="btnBulkEditFamilies" variant="outline" startIcon={<Icon as={SlidersHorizontal} />} onClick={() => { void navigate('/bulk-edit-families') }}>Bulk Edit</Button>
              <Button id="btnAddFamily" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-family') }}>Add Family</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblFamilies"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-family', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="families"
        emptyTitle="No Families Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first family.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteFamily"
        open={toDelete !== null}
        title="Delete Family"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <TransferFamilyDialog family={toTransfer} pageTitle={PAGE_TITLE} onClose={() => { setToTransfer(null) }} />
    </Stack>
  )
  //#endregion
}
