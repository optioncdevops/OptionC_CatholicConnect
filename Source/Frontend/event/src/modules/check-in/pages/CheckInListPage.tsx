import { useCallback, useMemo, useState } from 'react'
import { ArrowLeftRight, CheckCircle2, Undo2 } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
import { FilterBar, Heading, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCheckInAttendee, useCheckInList, useUndoCheckIn } from '../hooks/useCheckIn'
import type { CheckInAttendee } from '../types/CheckIn.types'
import { CHECK_IN_STATUS_OPTIONS, attendeeNameText, checkedInAtText, eventIdFromQuery, toCheckInQuery } from '../utils/checkInUtils'
import { CHECK_IN_STATUS } from '../validators/CheckIn.validator'
import { CheckInEventPicker } from './partials/CheckInEventPicker'
import { CheckInScanBox } from './partials/CheckInScanBox'

const PAGE_TITLE = 'Check-In'

/**
 * Check-In: the attendees of one event of the signed-in user's parish. The event comes from the address (`/check-in?eventId=12`); without it the
 * page shows the event picker. With Write and an event that is not Completed, a scan box checks an attendee in by code and the rows offer Check In
 * and Undo Check-In; otherwise only the list shows. The list is paged, searched, sorted and filtered by check-in status on the server (the column
 * ids `name`, `ticket`, `email` and `checkedInAt` are the sort keys the API whitelists).
 */
export default function CheckInListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/check-in')
  const { mutate: runCheckIn } = useCheckInAttendee()
  const undo = useUndoCheckIn()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string>(CHECK_IN_STATUS.all)
  const [toUndo, setToUndo] = useState<CheckInAttendee | null>(null)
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
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [eventId, runCheckIn])

  const confirmUndo = () => {
    if (!toUndo || eventId === undefined) return
    undo.mutate({ eventId, id: toUndo.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToUndo(null) },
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
    if (!canChange) return base
    return [
      ...base,
      actionsColumn<CheckInAttendee>((row) =>
        row.checkedInAt
          ? [{ key: 'undo', id: 'menuItemUndoCheckIn', label: 'Undo Check-In', icon: <Icon as={Undo2} />, tone: 'danger' as const, onSelect: () => { setToUndo(row) } }]
          : [{ key: 'checkIn', id: 'menuItemCheckInAttendee', label: 'Check In', icon: <Icon as={CheckCircle2} />, onSelect: () => { checkInRow(row) } }]),
    ]
  }, [canChange, checkInRow])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <Button id="btnChooseAnotherEvent" variant="outline" startIcon={<Icon as={ArrowLeftRight} />} onClick={() => { setParams({}) }}>Choose Another Event</Button>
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
          <Heading id="txtCheckInEventName" level={3}>{data?.eventName}</Heading>
          <Show when={data?.isCompleted}>
            <Alert tone="warning" title={PAGE_TITLE}>This event is completed: check-in can be viewed but not changed.</Alert>
          </Show>
        </Show>
        <Show when={canChange && eventId !== undefined}>
          <CheckInScanBox pageTitle={PAGE_TITLE} eventId={eventId ?? 0} />
        </Show>
        <FilterBar>
          <NativeSelect id="ddlCheckInStatus" label="Check-In Status" options={[...CHECK_IN_STATUS_OPTIONS]} value={status} onChange={(e) => { changeStatus(e.target.value) }} />
        </FilterBar>
        <DataTable
          id="tblCheckIns"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Name, Email Or Code"
          exportFileName="check-in"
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
