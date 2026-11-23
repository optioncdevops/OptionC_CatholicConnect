import { useCallback, useMemo, useRef, useState } from 'react'
import { ArrowLeftRight, CheckCircle2, Eye, Plus, Undo2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, answerColumns, EventMoreMenu } from '@modules/event-context'
import { useCheckInAttendee, useCheckInExport, useCheckInList, useUndoCheckIn } from '../hooks/useCheckIn'
import type { CheckInAttendee } from '../types/CheckIn.types'
import { CHECK_IN_STATUS_OPTIONS, attendeeNameText, checkedInAtText, eventIdFromQuery, toCheckInQuery } from '../utils/checkInUtils'
import { CHECK_IN_STATUS } from '../validators/CheckIn.validator'
import { CheckInEventPicker } from './partials/CheckInEventPicker'
import { CheckInScanBox } from './partials/CheckInScanBox'
import { LastCheckInCard } from './partials/LastCheckInCard'

const PAGE_TITLE = 'Check-In'

/**
 * Check-In: the attendees of one event of the signed-in user's parish. The event comes from the address (`/check-in?eventId=12`); without it the
 * page shows the event picker. With Write and an event that is not Completed, a scan box checks an attendee in by code and the rows offer Check In
 * and Undo Check-In; otherwise only the list shows. The list is paged, searched, sorted and filtered by check-in status on the server (the column
 * ids `name`, `ticket`, `email` and `checkedInAt` are the sort keys the API whitelists).
 */
export default function CheckInListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/check-in')
  const attendeeAccess = useFeatureAccess('/attendees')
  const checkIn = useCheckInAttendee()
  const { mutate: runCheckIn } = checkIn
  const undo = useUndoCheckIn()
  const loadAllCheckIns = useCheckInExport()
  /** The answers of every page, filled by the CSV export of the whole list and read by the answer columns. */
  const exportAnswers = useRef(new Map<string, string>())
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string>(CHECK_IN_STATUS.all)
  const [toUndo, setToUndo] = useState<CheckInAttendee | null>(null)
  const [lastCheckedIn, setLastCheckedIn] = useState<CheckInAttendee | null>(null)
  const { data, isLoading, isFetching, error } = useCheckInList(toCheckInQuery(eventId, status, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setStatus(CHECK_IN_STATUS.all)
    setParams({ eventId: String(id) })
  }

  const changeStatus = (value: string) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const checkInRow = useCallback((row: CheckInAttendee) => {
    if (eventId === undefined) return
    runCheckIn({ eventId, id: row.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setLastCheckedIn(result.data) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [eventId, runCheckIn])

  const addAttendee = () => { void navigate('/add-attendee', { state: { eventId: eventId ?? 0 } }) }

  const viewAttendee = useCallback((row: CheckInAttendee) => { void navigate('/edit-attendee', { state: { eventId: eventId ?? 0, id: row.id } }) }, [eventId, navigate])

  const confirmUndo = () => {
    if (!toUndo || eventId === undefined) return
    undo.mutate({ eventId, id: toUndo.id }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setLastCheckedIn((current) => (current?.id === toUndo.id ? null : current))
        setToUndo(null)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToUndo(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CheckInAttendee>[]>(() => {
    const base: ColumnDef<CheckInAttendee>[] = [
      { id: 'name', header: 'Name', accessorFn: (row) => attendeeNameText(row) },
      { id: 'ticket', header: 'Ticket', accessorKey: 'ticketName' },
      { id: 'code', header: 'Attendee Code', accessorKey: 'attendeeCode', enableSorting: false },
      { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '' },
      { id: 'checkedInAt', header: 'Check-In Time', accessorFn: (row) => checkedInAtText(row) },
      {
        id: 'status',
        header: 'Status',
        enableSorting: false,
        accessorFn: (row) => (row.checkedInAt ? 'Checked In' : 'Not Checked In'),
        cell: ({ row }) => (row.original.checkedInAt ? <Badge tone="success" dot>Checked In</Badge> : <Badge tone="neutral" dot>Not Checked In</Badge>),
      },
    ]
    const withAnswers = [...base, ...answerColumns<CheckInAttendee>(data?.questions ?? [], data?.answers ?? [], exportAnswers.current)]
    if (!canChange && !attendeeAccess.canRead) return withAnswers
    return [
      ...withAnswers,
      actionsColumn<CheckInAttendee>((row) => {
        const view = { key: 'view', id: 'menuItemViewCheckInAttendee', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { viewAttendee(row) } }
        const checkingIn = checkIn.isPending && checkIn.variables.id === row.id
        const change = row.checkedInAt
          ? { key: 'undo', id: 'menuItemUndoCheckIn', label: 'Undo Check-In', icon: <Icon as={Undo2} />, tone: 'danger' as const, onSelect: () => { setToUndo(row) } }
          : { key: 'checkIn', id: 'menuItemCheckInAttendee', label: 'Check In', icon: <Icon as={CheckCircle2} />, disabled: checkingIn, onSelect: () => { checkInRow(row) } }
        return [...(attendeeAccess.canRead ? [view] : []), ...(canChange ? [change] : [])]
      }),
    ]
  }, [canChange, attendeeAccess.canRead, checkIn.isPending, checkIn.variables, checkInRow, viewAttendee, data?.questions, data?.answers])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuCheckInMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange && attendeeAccess.canWrite}>
              <Button id="btnAddAttendee" startIcon={<Icon as={Plus} />} onClick={addAttendee}>Add Attendee</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <CheckInEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtCheckInEventName" eventId={eventId} name={data?.eventName} />
          <Show when={data?.isCompleted}>
            <Alert tone="warning" title={PAGE_TITLE}>This event is completed: check-in can be viewed but not changed.</Alert>
          </Show>
          <Show when={!data?.isCompleted && !access.canWrite}>
            <Alert tone="info" title={PAGE_TITLE}>Your role has read-only access, so the scan box and the check-in actions are hidden.</Alert>
          </Show>
        </Show>
        <Show when={canChange && eventId !== undefined}>
          <CheckInScanBox pageTitle={PAGE_TITLE} eventId={eventId ?? 0} onCheckedIn={setLastCheckedIn} />
          <LastCheckInCard attendee={lastCheckedIn} />
        </Show>
        <FilterBar>
          <NativeSelect id="ddlCheckInStatus" label="Check-In Status" options={[...CHECK_IN_STATUS_OPTIONS]} value={status} onChange={(e) => { changeStatus(e.target.value) }} />
        </FilterBar>
        <DataTable
          id="tblCheckIns"
          actionsPlacement="end"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Name, Email Or Code"
          exportFileName="check-in"
          exportAll={{ load: () => loadAllCheckIns(toCheckInQuery(eventId, status, state), exportAnswers.current), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
          emptyTitle="No Attendees Found"
          emptyDescription="Try a different search or status."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <ConfirmDialog
        id="dlgUndoCheckIn"
        open={toUndo !== null}
        title="Undo Check-In"
        message={toUndo ? `${attendeeNameText(toUndo)} Will Be Marked As Not Checked In.` : ''}
        confirmLabel="Undo Check-In"
        tone="danger"
        confirmIcon={<Icon as={Undo2} />}
        loading={undo.isPending}
        onConfirm={confirmUndo}
        onCancel={() => { setToUndo(null) }}
      />
    </Stack>
  )
  //#endregion
}
