import { useCallback, useMemo, useRef, useState } from 'react'
import { CheckCircle2, Eye, Undo2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect, FormPanelSection } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { answerColumns } from '@modules/event-context'
import { useCheckInAttendee, useCheckInExport, useCheckInList, useUndoCheckIn } from '../../hooks/useCheckIn'
import type { CheckInAttendee } from '../../types/CheckIn.types'
import { CHECK_IN_STATUS_OPTIONS, attendeeNameText, checkedInAtText, toCheckInQuery } from '../../utils/checkInUtils'
import { CHECK_IN_STATUS } from '../../validators/CheckIn.validator'
import { CheckInScanBox } from './CheckInScanBox'
import { LastCheckInCard } from './LastCheckInCard'

export interface CheckInPanelProps {
  /** The event whose attendees are checked in. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Check-In section of the Registrations page: the attendees of one event. With Write and an event that is not Completed, a scan box checks an attendee in by code and the rows
 * offer Check In and Undo Check-In; otherwise only the list shows. The list is paged, searched, sorted and filtered by check-in status on the server (the column ids `name`, `ticket`,
 * `email` and `checkedInAt` are the sort keys the API whitelists). Adding an attendee is done in the Attendees section of the same page.
 */
export function CheckInPanel({ eventId, pageTitle }: CheckInPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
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
  const changeStatus = (value: string) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const checkInRow = useCallback((row: CheckInAttendee) => {
    runCheckIn({ eventId, id: row.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setLastCheckedIn(result.data) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [eventId, runCheckIn, pageTitle])

  const viewAttendee = useCallback((row: CheckInAttendee) => { void navigate('/edit-attendee', { state: { eventId, id: row.id } }) }, [eventId, navigate])

  const confirmUndo = () => {
    if (!toUndo) return
    undo.mutate({ eventId, id: toUndo.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setLastCheckedIn((current) => (current?.id === toUndo.id ? null : current))
        setToUndo(null)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToUndo(null) },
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
    <FormPanelSection id="sectionCheckIn" title="Check-In">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <Show when={data?.isCompleted}>
          <Alert tone="warning" title={pageTitle}>This event is completed: check-in can be viewed but not changed.</Alert>
        </Show>
        <Show when={!data?.isCompleted && !access.canWrite}>
          <Alert tone="info" title={pageTitle}>Your role has read-only access, so the scan box and the check-in actions are hidden.</Alert>
        </Show>
      </Show>
      <SecondaryCard>
        <Stack gap={3}>
          <Show when={canChange}>
            <CheckInScanBox pageTitle={pageTitle} eventId={eventId} onCheckedIn={setLastCheckedIn} />
            <LastCheckInCard attendee={lastCheckedIn} />
          </Show>
          <DataTable
            id="tblCheckIns"
            embedded
            filters={<NativeSelect id="ddlCheckInStatus" label="Check-In Status" options={[...CHECK_IN_STATUS_OPTIONS]} value={status} onChange={(e) => { changeStatus(e.target.value) }} />}
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            exportFileName="check-in"
            exportAll={{ load: () => loadAllCheckIns(toCheckInQuery(eventId, status, state), exportAnswers.current), onError: (e) => { notify.failure(pageTitle, e) } }}
            emptyTitle="No Attendees Found"
            emptyDescription="Try a different search or status."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        </Stack>
        <ConfirmDialog
          id="dlgUndoCheckIn"
          open={toUndo !== null}
          title="Undo Check-In"
          message="Are you sure to undo the check-in of this Attendee? The attendee is marked as not checked in."
          confirmLabel="Undo Check-In"
          tone="warning"
          confirmIcon={<Icon as={Undo2} />}
          loading={undo.isPending}
          onConfirm={confirmUndo}
          onCancel={() => { setToUndo(null) }}
        />
      </SecondaryCard>
    </FormPanelSection>
  )
  //#endregion
}
