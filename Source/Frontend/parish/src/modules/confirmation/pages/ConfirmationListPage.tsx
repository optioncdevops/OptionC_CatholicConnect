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
import { useDeleteConfirmation, useConfirmations } from '../hooks/useConfirmations'
import type { ConfirmationRow } from '../types/Confirmation.types'
import { confirmationPersonName, toConfirmationQuery } from '../utils/confirmationUtils'

const PAGE_TITLE = 'Confirmation Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Confirmation register (legacy `confirmation`, "Confirmation Details"): the entries of the signed-in user's parish, paged, searched (prefix of the last
 * name, the first name or the id), filtered by the date of the confirmation and sorted on the server (the column ids are the sort keys the API whitelists:
 * `code`, `name`, `confirmationName`, `ministerName`, `confirmationDate`; the default is the newest first). A parishioner sees the entries of the own family. Each row opens the
 * certificate print page; a Read Only role (a parishioner) asks for a certificate or a correction with Request.
 */
export default function ConfirmationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/confirmation')
  const remove = useDeleteConfirmation()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<ConfirmationRow | null>(null)
  const { data, isLoading, isFetching, error } = useConfirmations(toConfirmationQuery(state, range))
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
  const columns = useMemo<ColumnDef<ConfirmationRow>[]>(() => [
    { id: 'code', header: 'Confirmation Id', accessorKey: 'code' },
    { id: 'family', header: 'Family Name', accessorFn: (row) => row.familyName ?? '-', enableSorting: false },
    { id: 'name', header: 'Member', accessorFn: (row) => confirmationPersonName(row) },
    { id: 'confirmationDate', header: 'Date Of Confirmation', accessorFn: (row) => formatDate(row.confirmationDate) },
    { id: 'confirmationName', header: 'Confirmation Name', accessorFn: (row) => row.confirmationName ?? '-' },
    { id: 'sponsor', header: 'Sponsor', accessorFn: (row) => row.sponsorName ?? '-', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    actionsColumn<ConfirmationRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditConfirmation' : 'menuItemViewConfirmation', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-confirmation', { state: { id: row.id } }) } },
      { key: 'certificate', id: 'menuItemConfirmationCertificate', label: 'View Certificate', icon: <Icon as={FileText} />, onSelect: () => { void navigate('/confirmation-certificate', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteConfirmation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : [{ key: 'request', id: 'menuItemRequestConfirmation', label: 'Request', icon: <Icon as={Send} />, onSelect: () => { void navigate('/sacrament-request', { state: { kind: 3, entryId: row.id, code: row.code, name: confirmationPersonName(row) } }) } }]),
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
              <Button id="btnImportConfirmation" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate('/import-confirmation') }}>Import</Button>
              <Button id="btnAddConfirmation" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-confirmation') }}>Add Confirmation</Button>
            </Row>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterConfirmationDate" label="Date Of Confirmation" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblConfirmations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-confirmation', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="confirmations"
        emptyTitle="No Confirmations Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first entry.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteConfirmation"
        open={toDelete !== null}
        title="Delete Confirmation"
        message={toDelete ? `The Confirmation Entry ${toDelete.code} Of ${confirmationPersonName(toDelete)} Will Be Deleted.` : ''}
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
