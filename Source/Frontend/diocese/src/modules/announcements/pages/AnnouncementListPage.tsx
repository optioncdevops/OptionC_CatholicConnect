import { useMemo, useState } from 'react'
import { Eye, Filter, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, DateRangeField } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useAnnouncementList, useDeleteAnnouncement } from '../hooks/useAnnouncements'
import type { AnnouncementDateRange, AnnouncementSummary } from '../types/Announcement.types'
import { ANNOUNCEMENT_PATHS, ANNOUNCEMENT_TITLE, EMPTY_ANNOUNCEMENT_RANGE, toAnnouncementQuery } from '../utils/announcementUtils'
import { validateAnnouncementRange } from '../validators/Announcement.validator'
import { AnnouncementViewModal } from './partials/AnnouncementViewModal'

/**
 * The announcements the signed-in user may see (legacy `announcement`): paged, sorted and searched on the server. The current announcements show first; a user who may write can switch
 * on Previous Announcements and filter them by a date range. View opens the text as text; Edit and Delete are offered only on the announcements the user wrote.
 */
export default function AnnouncementListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  const remove = useDeleteAnnouncement()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [showPrevious, setShowPrevious] = useState(false)
  const [range, setRange] = useState<AnnouncementDateRange>(EMPTY_ANNOUNCEMENT_RANGE)
  const [appliedRange, setAppliedRange] = useState<AnnouncementDateRange>()
  const [viewId, setViewId] = useState<number | null>(null)
  const [toDelete, setToDelete] = useState<AnnouncementSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useAnnouncementList(toAnnouncementQuery(state, appliedRange))
  //#endregion

  //#region Handlers
  const handleTogglePrevious = (checked: boolean) => {
    setShowPrevious(checked)
    if (checked) return
    setRange(EMPTY_ANNOUNCEMENT_RANGE)
    setAppliedRange(undefined)
    setState({ ...state, pageIndex: 0 })
  }

  const handleFilter = () => {
    const message = validateAnnouncementRange(range)
    if (message) {
      notify.warning(ANNOUNCEMENT_TITLE, message)
      return
    }
    setAppliedRange(range)
    setState({ ...state, pageIndex: 0 })
  }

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
    { id: 'title', header: 'Announcement Title', accessorKey: 'title' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (announcement) => formatDate(announcement.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (announcement) => formatDate(announcement.dateTo) },
    actionsColumn<AnnouncementSummary>((announcement) => [
      { key: 'view', id: 'menuItemViewAnnouncement', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(announcement.id) } },
      ...(access.canWrite && announcement.isAuthor
        ? [
            { key: 'edit', id: 'menuItemEditAnnouncement', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(ANNOUNCEMENT_PATHS.edit, { state: { id: announcement.id } }) } },
            { key: 'delete', id: 'menuItemDeleteAnnouncement', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(announcement) } },
          ]
        : []),
    ], (announcement) => announcement.title),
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
        <FilterBar>
          <FilterAction>
            <CommonSwitch name="chkPreviousAnnouncements" label="Previous Announcements" checked={showPrevious} onCheckedChange={handleTogglePrevious} />
          </FilterAction>
          <Show when={showPrevious}>
            <DateRangeField id="dtpPreviousAnnouncements" value={range} onChange={setRange} />
            <FilterAction>
              <Button id="btnFilterAnnouncements" variant="outline" startIcon={<Icon as={Filter} />} onClick={handleFilter}>Filter</Button>
            </FilterAction>
          </Show>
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
        searchPlaceholder="Search by title..."
        exportFileName="announcements"
        onRowClick={(row) => { setViewId(row.id) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Announcements Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first announcement.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <AnnouncementViewModal id={viewId} onClose={() => { setViewId(null) }} />
      <ConfirmDialog
        id="dlgDeleteAnnouncement"
        open={toDelete !== null}
        title="Delete Announcement"
        message={`Delete ${toDelete?.title ?? 'This Announcement'}? This Cannot Be Undone.`}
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
