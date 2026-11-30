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
import { useDeleteMatrimony, useMatrimonies } from '../hooks/useMatrimonies'
import type { MatrimonyRow } from '../types/Matrimony.types'
import { matrimonySpouseName, toMatrimonyQuery } from '../utils/matrimonyUtils'

const PAGE_TITLE = 'Matrimony Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Matrimony register (legacy `matrimony`, "Matrimony Details"): the entries of the signed-in user's parish, paged, searched (prefix of the groom's or the
 * bride's last or first name, or of the id), filtered by the date of the marriage and sorted on the server (the column ids are the sort keys the API whitelists:
 * `code`, `groomName`, `brideName`, `ministerName`, `marriageDate`; the default is the newest first). A parishioner sees the entries where the groom or the
 * bride is of the own family. Each row opens the certificate print page; a Read Only role (a parishioner) asks for a certificate or a correction with Request.
 */
export default function MatrimonyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/matrimony')
  const remove = useDeleteMatrimony()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<MatrimonyRow | null>(null)
  const { data, isLoading, isFetching, error } = useMatrimonies(toMatrimonyQuery(state, range))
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
  const columns = useMemo<ColumnDef<MatrimonyRow>[]>(() => [
    { id: 'code', header: 'Matrimony Id', accessorKey: 'code' },
    { id: 'groomName', header: 'Bridegroom', accessorFn: (row) => matrimonySpouseName(row, 'groom') },
    { id: 'brideName', header: 'Bride', accessorFn: (row) => matrimonySpouseName(row, 'bride') },
    { id: 'marriageDate', header: 'Date Of Marriage', accessorFn: (row) => formatDate(row.marriageDate) },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'firstWitnessName', header: 'Witness 1', accessorKey: 'firstWitnessName', enableSorting: false },
    { id: 'secondWitnessName', header: 'Witness 2', accessorKey: 'secondWitnessName', enableSorting: false },
    actionsColumn<MatrimonyRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditMatrimony' : 'menuItemViewMatrimony', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-matrimony', { state: { id: row.id } }) } },
      { key: 'certificate', id: 'menuItemMatrimonyCertificate', label: 'View Certificate', icon: <Icon as={FileText} />, onSelect: () => { void navigate('/matrimony-certificate', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteMatrimony', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : [{
          key: 'request', id: 'menuItemRequestMatrimony', label: 'Request', icon: <Icon as={Send} />,
          onSelect: () => { void navigate('/sacrament-request', { state: { kind: 4, entryId: row.id, code: row.code, name: `${matrimonySpouseName(row, 'groom')} & ${matrimonySpouseName(row, 'bride')}` } }) },
        }]),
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
              <Button id="btnImportMatrimony" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-matrimony') }}>Import</Button>
              <Button id="btnAddMatrimony" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-matrimony') }}>Add Matrimony</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterMarriageDate" label="Date Of Marriage" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblMatrimonies"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-matrimony', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="matrimony"
        emptyTitle="No Matrimony Entries Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first entry.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteMatrimony"
        open={toDelete !== null}
        title="Delete Matrimony"
        message={toDelete ? `The Matrimony Entry ${toDelete.code} Of ${matrimonySpouseName(toDelete, 'groom')} And ${matrimonySpouseName(toDelete, 'bride')} Will Be Deleted.` : ''}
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
