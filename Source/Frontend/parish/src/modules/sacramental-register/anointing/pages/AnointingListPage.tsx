import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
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
import { useAnointings, useDeleteAnointing } from '../hooks/useAnointings'
import type { AnointingRow } from '../types/Anointing.types'
import { anointingPersonName, toAnointingQuery } from '../utils/anointingUtils'

const PAGE_TITLE = 'Anointing Of The Sick Details'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * The Anointing of the Sick register (legacy `anointing-sick`, "Anointing of the Sick Details"): the entries of the signed-in user's parish, paged, searched
 * (prefix of the last name, the first name or the id), filtered by the date of the anointing and sorted on the server (the column ids are the sort keys the API
 * whitelists: `code`, `name`, `ministerName`, `anointingDate`; the default is the newest first). A parishioner sees the entries of the own family. The legacy
 * register had no certificate.
 */
export default function AnointingListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/anointing-sick')
  const remove = useDeleteAnointing()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<AnointingRow | null>(null)
  const { data, isLoading, isFetching, error } = useAnointings(toAnointingQuery(state, range))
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
  const columns = useMemo<ColumnDef<AnointingRow>[]>(() => [
    { id: 'code', header: 'Anointing Id', accessorKey: 'code' },
    { id: 'family', header: 'Family Name', accessorFn: (row) => row.familyName ?? '-', enableSorting: false },
    { id: 'name', header: 'Member', accessorFn: (row) => anointingPersonName(row) },
    { id: 'anointingDate', header: 'Date Of Anointing', accessorFn: (row) => formatDate(row.anointingDate) },
    { id: 'location', header: 'Parish Or Hospital', accessorFn: (row) => row.location ?? '-', enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'massDate', header: 'Mass Conducted On', accessorFn: (row) => (row.massDate ? formatDate(row.massDate) : '-'), enableSorting: false },
    actionsColumn<AnointingRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditAnointing' : 'menuItemViewAnointing', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-anointing', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteAnointing', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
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
            <Button id="btnAddAnointing" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-anointing') }}>Add Anointing Of The Sick</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="filterAnointingDate" label="Date Of Anointing" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblAnointings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-anointing', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="anointing-of-the-sick"
        emptyTitle="No Anointing Of The Sick Entries Found"
        emptyDescription={access.canWrite ? 'Try a different search or date range, or add the first entry.' : 'Try a different search or date range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteAnointing"
        open={toDelete !== null}
        title="Delete Anointing Of The Sick"
        message={toDelete ? `The Anointing Of The Sick Entry ${toDelete.code} Of ${anointingPersonName(toDelete)} Will Be Deleted.` : ''}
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
