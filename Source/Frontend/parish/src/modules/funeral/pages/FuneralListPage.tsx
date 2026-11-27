import { useMemo, useState } from 'react'
import { FileText, Pencil, Plus, Send, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteFuneral, useFunerals } from '../hooks/useFunerals'
import type { FuneralRow } from '../types/Funeral.types'
import { funeralPersonName, toFuneralQuery } from '../utils/funeralUtils'

const PAGE_TITLE = 'Bereavement And Funerals Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Bereavement and Funerals register (legacy `bereavement-funerals`, "Bereavement and Funerals Details"): the entries of the signed-in user's parish, paged,
 * searched (prefix of the last name, the first name or the id), filtered by the date of death and sorted on the server (the column ids are the sort keys the
 * API whitelists: `code`, `name`, `deathDate`, `burialDate`, `ministerName`; the default is the newest death first). A parishioner sees the entries of the own
 * family. Each row opens the death and burial certificate; a Read Only role (a parishioner) asks for a certificate or a correction with Request.
 */
export default function FuneralListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/funerals')
  const remove = useDeleteFuneral()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<FuneralRow | null>(null)
  const { data, isLoading, isFetching, error } = useFunerals(toFuneralQuery(state, range))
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
  const columns = useMemo<ColumnDef<FuneralRow>[]>(() => [
    { id: 'code', header: 'Funeral Id', accessorKey: 'code' },
    { id: 'family', header: 'Family Name', accessorFn: (row) => row.familyName ?? '-', enableSorting: false },
    { id: 'name', header: 'Name', accessorFn: (row) => funeralPersonName(row) },
    { id: 'deathDate', header: 'Date Of Death', accessorFn: (row) => formatDate(row.dateOfDeath) },
    { id: 'placeOfDeath', header: 'Place Of Death', accessorKey: 'placeOfDeath', enableSorting: false },
    { id: 'burialDate', header: 'Date Of Burial', accessorFn: (row) => formatDate(row.burialDate) },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    actionsColumn<FuneralRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditFuneral' : 'menuItemViewFuneral', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-funeral', { state: { id: row.id } }) } },
      { key: 'certificate', id: 'menuItemFuneralCertificate', label: 'View Certificate', icon: <Icon as={FileText} />, onSelect: () => { void navigate('/funeral-certificate', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteFuneral', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : [{ key: 'request', id: 'menuItemRequestFuneral', label: 'Request', icon: <Icon as={Send} />, onSelect: () => { void navigate('/sacrament-request', { state: { kind: 5, entryId: row.id, code: row.code, name: funeralPersonName(row) } }) } }]),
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
            <Button id="btnAddFuneral" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-funeral') }}>Add Funeral</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterDeathDate" label="Date Of Death" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblFunerals"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-funeral', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="funerals"
        emptyTitle="No Funeral Entries Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first entry.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteFuneral"
        open={toDelete !== null}
        title="Delete Funeral"
        message={toDelete ? `The Funeral Entry ${toDelete.code} Of ${funeralPersonName(toDelete)} Will Be Deleted And A Linked Member Will Be Active Again.` : ''}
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
