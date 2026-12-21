import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useAnnouncementList, useDeleteAnnouncement } from '../hooks/useAnnouncements'
import type { AnnouncementDateRange, AnnouncementSummary } from '../types/Announcement.types'
import { ANNOUNCEMENT_PATHS, ANNOUNCEMENT_TITLE, INITIAL_ANNOUNCEMENT_TABLE_STATE, defaultAnnouncementRange, displayAnnouncementTitle, toAnnouncementQuery } from '../utils/announcementUtils'
import { validateAnnouncementRange } from '../validators/Announcement.validator'

/**
 * The announcements the signed-in user may see (legacy `announcement`): paged, sorted and searched on the server, latest start date first. A user who may write gets a date range that opens
 * at one month before to one month after today (two date pickers that reload the list on change); a Read Only user sees the current announcements (the server refuses his range with 403). View opens the text as text; Edit and Delete are offered only on the announcements the user wrote.
 */
export default function AnnouncementListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  const remove = useDeleteAnnouncement()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_ANNOUNCEMENT_TABLE_STATE)
  const [range, setRange] = useState<AnnouncementDateRange>(defaultAnnouncementRange)
  const [appliedRange, setAppliedRange] = useState<AnnouncementDateRange>(defaultAnnouncementRange)
  const [toDelete, setToDelete] = useState<AnnouncementSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useAnnouncementList(toAnnouncementQuery(state, access.canWrite ? appliedRange : undefined))
  //#endregion

  //#region Handlers
  // A date change reloads the list at once when both dates are set and in order; a half-filled range waits for the other date.
  const handleRange = (next: AnnouncementDateRange) => {
    setRange(next)
    if (validateAnnouncementRange(next)) return
    setAppliedRange(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const openView = (id: number) => { void navigate(ANNOUNCEMENT_PATHS.view, { state: { id } }) }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(ANNOUNCEMENT_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(ANNOUNCEMENT_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AnnouncementSummary>[]>(() => [
    { id: 'postTo', header: 'Post To', accessorKey: 'postTo', enableSorting: false },
    { id: 'title', header: 'Announcement Title', accessorFn: (announcement) => displayAnnouncementTitle(announcement.title) },
    { id: 'dateFrom', header: 'Date From', accessorFn: (announcement) => formatDate(announcement.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (announcement) => formatDate(announcement.dateTo) },
    actionsColumn<AnnouncementSummary>((announcement) => [
      { key: 'view', id: 'menuItemViewAnnouncement', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(ANNOUNCEMENT_PATHS.view, { state: { id: announcement.id } }) } },
      ...(access.canWrite && announcement.isAuthor
        ? [
            { key: 'edit', id: 'menuItemEditAnnouncement', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(ANNOUNCEMENT_PATHS.edit, { state: { id: announcement.id } }) } },
            { key: 'delete', id: 'menuItemDeleteAnnouncement', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(announcement) } },
          ]
        : []),
    ], (announcement) => displayAnnouncementTitle(announcement.title)),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={ANNOUNCEMENT_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddAnnouncement" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.add) }}>Add Announcement</Button>
        ) : undefined}
      />
      <Show when={access.canWrite}>
        <FilterBar fit>
          <DatePicker name="dtpAnnouncementFrom" label="From" clearable={false} placeholder="Select start date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { handleRange({ ...range, from: from ?? '' }) }} />
          <DatePicker name="dtpAnnouncementTo" label="To" clearable={false} placeholder="Select end date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { handleRange({ ...range, to: to ?? '' }) }} />
        </FilterBar>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={ANNOUNCEMENT_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblAnnouncements"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="announcements"
        onRowClick={(row) => { openView(row.id) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Announcements Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first announcement.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteAnnouncement"
        open={toDelete !== null}
        title="Delete Announcement"
        message="Are you sure to delete this Announcement? This cannot be undone."
        recordName={toDelete ? displayAnnouncementTitle(toDelete.title) : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
