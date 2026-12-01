import { useMemo, useState } from 'react'
import { FileText, Pencil, Plus, Send, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useBaptisms, useDeleteBaptism } from '../hooks/useBaptisms'
import type { BaptismRow } from '../types/Baptism.types'
import { godparents, personName, toBaptismQuery } from '../utils/baptismUtils'

const PAGE_TITLE = 'Baptism Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Baptism register (legacy `baptism`, "Baptism Details"): the entries of the signed-in user's parish, paged, searched (prefix of the last name, the first
 * name or the id), filtered by the date of baptism and sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`,
 * `baptismName`, `ministerName`, `baptismDate`; the default is the newest first). A parishioner sees the entries of the own family. Each row opens the
 * certificate print page; a Read Only role (a parishioner) asks for a certificate or a correction with Request.
 */
export default function BaptismListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/baptism')
  const remove = useDeleteBaptism()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<BaptismRow | null>(null)
  const { data, isLoading, isFetching, error } = useBaptisms(toBaptismQuery(state, range))
  //#endregion

  //#region Handlers
  const changeRange = (value: DateRange) => {
    setRange(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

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
  const columns = useMemo<ColumnDef<BaptismRow>[]>(() => [
    { id: 'code', header: 'Baptism Id', accessorKey: 'code' },
    { id: 'family', header: 'Family Name', accessorFn: (row) => row.familyName ?? '-', enableSorting: false },
    { id: 'name', header: 'Member', accessorFn: (row) => personName(row) },
    { id: 'baptismDate', header: 'Date Of Baptism', accessorFn: (row) => formatDate(row.baptismDate) },
    { id: 'baptismName', header: 'Baptism Name', accessorKey: 'baptismName' },
    { id: 'godparents', header: 'God Parents', accessorFn: (row) => godparents(row), enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    actionsColumn<BaptismRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditBaptism' : 'menuItemViewBaptism', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-baptism', { state: { id: row.id } }) } },
      { key: 'certificate', id: 'menuItemBaptismCertificate', label: 'View Certificate', icon: <Icon as={FileText} />, onSelect: () => { void navigate('/baptism-certificate', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteBaptism', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : [{ key: 'request', id: 'menuItemRequestBaptism', label: 'Request', icon: <Icon as={Send} />, onSelect: () => { void navigate('/sacrament-request', { state: { kind: 1, entryId: row.id, code: row.code, name: personName(row) } }) } }]),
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
            <Row gap={2}>
              <Button id="btnImportBaptism" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-baptism') }}>Import</Button>
              <Button id="btnAddBaptism" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-baptism') }}>Add Baptism</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterBaptismDate" label="Date Of Baptism" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblBaptisms"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-baptism', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="baptisms"
        emptyTitle="No Baptisms Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first baptism.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteBaptism"
        open={toDelete !== null}
        title="Delete Baptism"
        message={toDelete ? `The Baptism Entry ${toDelete.code} Of ${personName(toDelete)} Will Be Deleted.` : ''}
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
