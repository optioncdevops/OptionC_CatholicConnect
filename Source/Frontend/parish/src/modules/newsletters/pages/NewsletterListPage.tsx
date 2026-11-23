import { useMemo, useState } from 'react'
import { FileDown, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DateRangeField, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useDeleteNewsletter, useNewsletterFile, useNewsletters } from '../hooks/useNewsletters'
import type { Newsletter } from '../types/Newsletter.types'
import { toNewsletterQuery } from '../utils/newsletterUtils'
import { NewsletterDialog } from './partials/NewsletterDialog'

const PAGE_TITLE = 'Newsletters'

/**
 * Newsletters (legacy `newsletter`): the newsletters of the parish, paged, searched (prefix of the name) and sorted on the server (`dateFrom`, latest first,
 * `name`), with an optional date range; a newsletter is added and edited in a dialog (P57: an edit was missing in the legacy) and its file is downloaded
 * through the API.
 */
export default function NewsletterListPage() {
  //#region Hooks
  const access = useFeatureAccess('/newsletters')
  const remove = useDeleteNewsletter()
  const { mutate: openFile } = useNewsletterFile()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [range, setRange] = useState<DateRange>({ from: '', to: '' })
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editing, setEditing] = useState<Newsletter>()
  const [toDelete, setToDelete] = useState<Newsletter | null>(null)
  const { data, isLoading, isFetching, error } = useNewsletters(toNewsletterQuery(state, range))
  //#endregion

  //#region Handlers
  const changeRange = (value: DateRange) => {
    setRange(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const close = () => { setDialogOpen(false); setEditing(undefined) }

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
  const columns = useMemo<ColumnDef<Newsletter>[]>(() => [
    { id: 'name', header: 'Newsletter Name', accessorKey: 'name' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    { id: 'file', header: 'File', accessorFn: (row) => `${row.originalFileName} (${formatFileSize(row.sizeBytes)})`, enableSorting: false },
    actionsColumn<Newsletter>((row) => [
      {
        key: 'download', id: 'menuItemDownloadNewsletter', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => {
          openFile(row.id, { onSuccess: (file) => { saveFile(file, row.originalFileName) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
        },
      },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditNewsletter', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row); setDialogOpen(true) } },
            { key: 'delete', id: 'menuItemDeleteNewsletter', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [access.canWrite, openFile])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddNewsletter" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(undefined); setDialogOpen(true) }}>Add Newsletter</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <DateRangeField id="dtpNewsletterRange" label="Date Range" value={range} onChange={changeRange} />
      </FilterBar>
      <DataTable
        id="tblNewsletters"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by newsletter name"
        exportFileName="newsletters"
        emptyTitle="No Newsletters Found"
        emptyDescription={access.canWrite ? 'Try a different search or range, or add the first newsletter.' : 'Try a different search or range.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialogOpen}>
        <NewsletterDialog row={editing} pageTitle={PAGE_TITLE} onClose={close} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteNewsletter"
        open={toDelete !== null}
        title="Delete Newsletter"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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