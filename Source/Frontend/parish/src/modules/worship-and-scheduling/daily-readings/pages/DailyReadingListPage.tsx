import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDailyReadings, useDeleteDailyReading } from '../hooks/useDailyReadings'
import type { DailyReadingRow } from '../types/DailyReading.types'
import { toDailyReadingQuery } from '../utils/dailyReadingUtils'

const PAGE_TITLE = 'Daily Reading'

/**
 * Daily Reading (legacy `daily-reading`): the parish's own readings, paged, searched (prefix of the title or the book) and sorted on the server (the column
 * ids are the sort keys the API whitelists: `readingDate`, `title`, `bookName`).
 */
export default function DailyReadingListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/daily-readings')
  const remove = useDeleteDailyReading()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<DailyReadingRow | null>(null)
  const { data, isLoading, isFetching, error } = useDailyReadings(toDailyReadingQuery(state))
  //#endregion

  //#region Handlers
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
  const columns = useMemo<ColumnDef<DailyReadingRow>[]>(() => [
    { id: 'title', header: 'Reading Title', accessorKey: 'title' },
    { id: 'readingDate', header: 'Reading Date', accessorFn: (row) => formatDate(row.readingDate) },
    { id: 'bookName', header: 'Book Name', accessorKey: 'bookName' },
    { id: 'bibleVerse', header: 'Bible Verse', accessorKey: 'bibleVerse', enableSorting: false },
    { id: 'reference', header: 'Reference', accessorFn: (row) => row.reference ?? '-', enableSorting: false },
    actionsColumn<DailyReadingRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditDailyReading' : 'menuItemViewDailyReading', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-daily-reading', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteDailyReading', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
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
            <Button id="btnAddDailyReading" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-daily-reading') }}>Add Reading</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDailyReadings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-daily-reading', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="daily-reading"
        emptyTitle="No Readings Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first reading.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteDailyReading"
        open={toDelete !== null}
        title="Delete Reading"
        message="Are you sure to delete this Reading? This cannot be undone."
        recordName={toDelete?.title}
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
