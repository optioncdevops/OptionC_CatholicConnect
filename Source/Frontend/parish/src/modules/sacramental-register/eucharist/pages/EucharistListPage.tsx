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
import { useDeleteEucharist, useEucharists } from '../hooks/useEucharists'
import type { EucharistRow } from '../types/Eucharist.types'
import { eucharistPersonName, toEucharistQuery } from '../utils/eucharistUtils'

const PAGE_TITLE = 'Holy Eucharist Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Holy Eucharist register (legacy `eucharist`, "Holy Eucharist Details"): the entries of the signed-in user's parish, paged, searched (prefix of the last
 * name, the first name or the id), filtered by the date of the holy eucharist and sorted on the server (the column ids are the sort keys the API whitelists:
 * `code`, `name`, `ministerName`, `eucharistDate`; the default is the newest first). A parishioner sees the entries of the own family. Each row opens the
 * certificate print page; a Read Only role (a parishioner) asks for a certificate or a correction with Request.
 */
export default function EucharistListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/eucharist')
  const remove = useDeleteEucharist()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<EucharistRow | null>(null)
  const { data, isLoading, isFetching, error } = useEucharists(toEucharistQuery(state, range))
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
  const columns = useMemo<ColumnDef<EucharistRow>[]>(() => [
    { id: 'code', header: 'Eucharist Id', accessorKey: 'code' },
    { id: 'family', header: 'Family Name', accessorFn: (row) => row.familyName ?? '-', enableSorting: false },
    { id: 'name', header: 'Member', accessorFn: (row) => eucharistPersonName(row) },
    { id: 'eucharistDate', header: 'Date Of Holy Eucharist', accessorFn: (row) => formatDate(row.eucharistDate) },
    { id: 'reconciliationDate', header: 'Date Of Reconciliation', accessorFn: (row) => (row.reconciliationDate ? formatDate(row.reconciliationDate) : '-'), enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    actionsColumn<EucharistRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditEucharist' : 'menuItemViewEucharist', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-eucharist', { state: { id: row.id } }) } },
      { key: 'certificate', id: 'menuItemEucharistCertificate', label: 'View Certificate', icon: <Icon as={FileText} />, onSelect: () => { void navigate('/eucharist-certificate', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteEucharist', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : [{ key: 'request', id: 'menuItemRequestEucharist', label: 'Request', icon: <Icon as={Send} />, onSelect: () => { void navigate('/sacrament-request', { state: { kind: 2, entryId: row.id, code: row.code, name: eucharistPersonName(row) } }) } }]),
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
              <Button id="btnImportEucharist" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-eucharist') }}>Import</Button>
              <Button id="btnAddEucharist" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-eucharist') }}>Add Holy Eucharist</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterEucharistDate" label="Date Of Holy Eucharist" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblEucharists"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-eucharist', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="holy-eucharist"
        emptyTitle="No Holy Eucharist Entries Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first entry.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteEucharist"
        open={toDelete !== null}
        title="Delete Holy Eucharist"
        message={toDelete ? `The Holy Eucharist Entry ${toDelete.code} Of ${eucharistPersonName(toDelete)} Will Be Deleted.` : ''}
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
