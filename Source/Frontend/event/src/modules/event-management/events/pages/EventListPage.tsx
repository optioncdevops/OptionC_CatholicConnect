import { useMemo, useState, type ReactNode } from 'react'
import { Archive, ArchiveRestore, CalendarClock, CalendarDays, CircleCheck, Copy, Eye, Flag, Globe, List, Pencil, Play, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { promotionService } from '@modules/promotions'
import { PageHeader, Show, Stack, Text, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { EventStatusModal } from '../components/EventStatusModal'
import { useArchiveEvent, useCopyEvent, useDeleteEvent, useEventList, useEventOptions, useRestoreEvent } from '../hooks/useEvents'
import type { EventListSummaryRow, EventTabKey } from '../types/Event.types'
import { EVENT_TABS, canEditEvent, canEditPlannedEvent, checklistText, eventHasEnded, eventHasStarted, eventTabFromQuery, statusIdOfName, statusMovesOf, toEventQuery, toLocalDateTime } from '../utils/eventUtils'

const PAGE_TITLE = 'Events'

/** The icon at the end of each tab button, by tab key. */
const TAB_ICONS: Record<EventTabKey, ReactNode> = { all: <Icon as={List} />, ongoing: <Icon as={Play} />, upcoming: <Icon as={CalendarClock} />, past: <Icon as={CircleCheck} />, archived: <Icon as={Archive} /> }

/** An upcoming event has up to seven actions; the three primary ones (View, Public Preview, Edit) stay as icon buttons and Copy, Change Status, Archive and Delete open from the row's "..." menu with text labels (QA D04). */
const MAX_DIRECT_ACTIONS = 4

/**
 * Events: the events of the signed-in user's parish in five tabs (All, Ongoing, Upcoming, Past; the API derives them from the dates on its own
 * clock, and Archived, the events that were archived: they appear in no other tab and only View and Restore are offered there), paged, searched (prefix of the name) and sorted on the server (the column ids are the sort keys the API whitelists: `name`, `startsAt`,
 * `endsAt`, `location`, `status`). Every role with Read can open an event; Edit and Delete show only with Write and only for an Upcoming event (the legacy rule); the Status icon shows with Write whenever the status has a move to offer.
 */
export default function EventListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const access = useFeatureAccess('/events')
  const remove = useDeleteEvent()
  const copy = useCopyEvent()
  const archive = useArchiveEvent()
  const restore = useRestoreEvent()
  const options = useEventOptions(access.canWrite)
  const statuses = options.data?.statuses
  //#endregion

  //#region States
  const [tab, setTab] = useState<EventTabKey>(() => eventTabFromQuery(params.get('tab')))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<EventListSummaryRow | null>(null)
  const [toCopy, setToCopy] = useState<EventListSummaryRow | null>(null)
  const [statusRow, setStatusRow] = useState<EventListSummaryRow | null>(null)
  const { data, isLoading, isFetching, error } = useEventList(toEventQuery(tab, state))
  //#endregion

  //#region Handlers
  const changeTab = (key: EventTabKey) => {
    setTab(key)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }

  const confirmCopy = () => {
    if (!toCopy) return
    copy.mutate(toCopy.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToCopy(null); void navigate(`/events/${String(result.data)}`) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToCopy(null) },
    })
  }

  // The public page of an event opens from its encrypted address, which the API makes. The tab is opened at once (a pop-up blocker only allows that inside the click) and sent to the address when it arrives.
  const openPublicPreview = async (eventId: number) => {
    const tab = window.open('about:blank', '_blank')
    try {
      const links = await promotionService.shareLinks(eventId)
      if (tab) {
        tab.opener = null
        tab.location.href = links.data.registrationUrl
      }
    } catch (e) {
      tab?.close()
      notify.failure(PAGE_TITLE, e)
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EventListSummaryRow>[]>(() => [
    { id: 'name', header: 'Event Name', accessorKey: 'name' },
    { id: 'startsAt', header: 'Starts', accessorFn: (row) => formatDateTime(toLocalDateTime(row.startDate, row.startTime)) },
    { id: 'endsAt', header: 'Ends', accessorFn: (row) => formatDateTime(toLocalDateTime(row.endDate, row.endTime)) },
    { id: 'location', header: 'Location', accessorKey: 'locationName' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'participants', header: 'Registered', accessorFn: (row) => row.participantCount, enableSorting: false, meta: { align: 'right' } },
    { id: 'checklist', header: 'Checklist', accessorFn: (row) => checklistText(row), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={row.original.isCompleted ? 'success' : 'primary'}>{row.original.statusName}</Badge> },
    actionsColumn<EventListSummaryRow>((row) => {
      const canChange = access.canWrite && canEditEvent(row)
      const canEdit = access.canWrite && canEditPlannedEvent(row)
      // The status icon shows to a writer when the status has a move to offer (a Completed event can be reopened, a started one completed or cancelled).
      const canMoveStatus = access.canWrite && statuses !== undefined && statusMovesOf(statuses, statusIdOfName(statuses, row.statusName), eventHasEnded(row)).length > 0
      // An archived event can only be viewed and restored (it is read only and not public).
      if (tab === 'archived') {
        return [
          { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(`/events/${String(row.id)}`) } },
          ...(access.canWrite ? [{ key: 'restore', id: 'menuItemRestoreEvent', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { restore.mutate(row.id, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } }) } }] : []),
        ]
      }
      return [
        { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(`/events/${String(row.id)}`) } },
        { key: 'preview', id: 'menuItemPublicPreviewEvent', label: 'Public Preview', icon: <Icon as={Globe} />, onSelect: () => { void openPublicPreview(row.id) } },
        ...(canEdit ? [{ key: 'edit', id: 'menuItemEditEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(`/events/${String(row.id)}/edit`) } }] : []),
        ...(access.canWrite ? [{ key: 'copy', id: 'menuItemCopyEvent', label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { setToCopy(row) } }] : []),
        ...(canMoveStatus ? [{ key: 'status', id: 'menuItemStatusEvent', label: 'Change Status', icon: <Icon as={Flag} />, onSelect: () => { setStatusRow(row) } }] : []),
        ...(access.canWrite ? [{ key: 'archive', id: 'menuItemArchiveEvent', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { archive.mutate(row.id, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } }) } }] : []),
        ...(canChange ? [{ key: 'delete', id: 'menuItemDeleteEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
      ]
    }, (row) => row.name, MAX_DIRECT_ACTIONS),
  ], [navigate, access.canWrite, statuses, archive, restore, tab])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <>
            <Button id="btnEventsCalendarView" variant="outline" startIcon={<Icon as={CalendarDays} />} onClick={() => { void navigate('/events-calendar') }}>Calendar View</Button>
            <Show when={access.canWrite}>
              <Button id="btnAddEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/events/new') }}>Add Event</Button>
            </Show>
          </>
        }
      />
      <PagePanel>
      <ButtonNavbar id="navEvents" ariaLabel="Choose Event View" items={EVENT_TABS.map((item) => ({ key: item.key, id: `tabEvents${item.label}`, label: item.label, icon: TAB_ICONS[item.key] }))} value={tab} onChange={changeTab} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="events"
        initiallyHidden={['endsAt', 'category', 'checklist']}
        emptyTitle="No Events Found"
        emptyDescription={access.canWrite ? 'Try a different tab or search, or add the first event.' : 'Try a different tab or search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      </PagePanel>
      <EventStatusModal event={statusRow} statuses={statuses ?? []} pageTitle={PAGE_TITLE} onClose={() => { setStatusRow(null) }} />
      <ConfirmDialog
        id="dlgCopyEvent"
        open={toCopy !== null}
        title="Copy Event"
        message={
          <Stack gap={2}>
            <Text>A new Planned event is created with the setup of this event. The original event is not changed.</Text>
            <Text weight="semibold">Copied</Text>
            <Text>Basic details, location, category, type, coordinator, fundraising, greetings, registration form and settings, tickets (with new barcodes) and discounts, speakers, sponsors, budget, checklist (every task starts not done), in-kind items, live streams, contacts and badge templates.</Text>
            <Text weight="semibold">Not Copied</Text>
            <Text>Bookings, attendees, orders, payments, donations, pledges, invitations, surveys, feedback, notifications, expenses, images, the photo gallery and uploaded files (cover image, logos, badge backgrounds).</Text>
            <Text weight="semibold">Dates</Text>
            <Text>{toCopy && eventHasStarted(toCopy)
              ? 'This event has already started, so the copy moves forward by whole days to the next upcoming date (same time of day, same length). The dates of ticket sales, registration, discounts, tasks and live streams move by the same number of days.'
              : 'The copy keeps the same start and end dates as this event.'}</Text>
            <Text>The copy is named "Copy of" followed by the event name, and opens when it is created.</Text>
          </Stack>
        }
        recordName={toCopy?.name}
        answers="labels"
        confirmLabel="Confirm"
        cancelLabel="Cancel"
        tone="primary"
        loading={copy.isPending}
        onConfirm={confirmCopy}
        onCancel={() => { setToCopy(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteEvent"
        open={toDelete !== null}
        title="Delete Event"
        message="Are you sure to delete this Event? This cannot be undone."
        recordName={toDelete?.name}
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
