import { useCallback, useMemo, useState } from 'react'
import { ArrowLeft, CheckCheck, XCircle } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useTrainingAttendance, useTrainingEventDetails, useUpdateAttendance } from '../hooks/useTraining'
import type { TrainingAttendee } from '../types/Training.types'
import { EVERY_ATTENDEE, TRAINING_ATTENDANCE_TITLE, TRAINING_PATHS, attendanceStateFrom, registrantName } from '../utils/trainingUtils'

/**
 * The attendance of one session (legacy `/training-event-list/attendance/:sessionId`; here `/training-attendance` with the session and
 * event ids in `location.state`): the registered people of the event, each marked attended or not. Every change is saved at once and
 * answers with the API's message; "Mark All Attended" and "Clear All" change every registrant (the legacy header checkbox, user id -1).
 * Marking a person attended also writes the person's professional-development credit in the school system, so unticking a person and
 * "Clear All" ask first (they delete those credit records). The event's name is shown above the session. The legacy API cannot page,
 * so the table works in the browser (client mode).
 */
export default function TrainingAttendancePage() {
  //#region Hooks
  const navigate = useNavigate()
  const locationState: unknown = useLocation().state
  const page = useMemo(() => attendanceStateFrom(locationState), [locationState])
  const access = useFeatureAccess(TRAINING_PATHS.list)
  const attendance = useTrainingAttendance(page?.sessionId)
  const update = useUpdateAttendance()
  const eventId = page?.eventId ?? attendance.data?.eventId
  const event = useTrainingEventDetails(eventId, eventId !== undefined)
  //#endregion

  //#region States
  /** An attendance removal waiting for its confirmation: one person, or every registrant (`EVERY_ATTENDEE`). */
  const [toClear, setToClear] = useState<TrainingAttendee | typeof EVERY_ATTENDEE | null>(null)
  //#endregion

  //#region Handlers
  const { mutate: saveAttendance } = update
  const handleChange = useCallback((userId: number, attended: boolean) => {
    if (!page) return
    saveAttendance({ eventSessionId: page.sessionId, userId, attended }, {
      onSuccess: (result) => { notify.result(TRAINING_ATTENDANCE_TITLE, result) },
      onError: (e) => { notify.failure(TRAINING_ATTENDANCE_TITLE, e) },
    })
  }, [page, saveAttendance])

  /** A tick saves at once; an untick (or Clear All) asks first, because it deletes the person's PD credit record of the session. */
  const handleToggle = useCallback((row: TrainingAttendee, checked: boolean) => {
    if (checked) handleChange(row.userId, true)
    else setToClear(row)
  }, [handleChange])

  const handleConfirmClear = () => {
    if (toClear !== null) handleChange(toClear === EVERY_ATTENDEE ? EVERY_ATTENDEE : toClear.userId, false)
    setToClear(null)
  }

  const handleBack = () => {
    if (eventId === undefined) void navigate(TRAINING_PATHS.list)
    else void navigate(TRAINING_PATHS.edit, { state: { id: eventId } })
  }
  //#endregion

  //#region Columns
  const canWrite = access.canWrite
  const columns = useMemo<ColumnDef<TrainingAttendee>[]>(() => [
    {
      id: 'attended',
      header: 'Attended',
      accessorFn: (row) => (row.attended ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <CommonCheckbox
          name={`chkAttended${String(row.original.userId)}`}
          label="Attended"
          checked={row.original.attended}
          disabled={!canWrite}
          onCheckedChange={(checked) => { handleToggle(row.original, checked) }}
        />
      ),
    },
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'school', header: 'School', accessorKey: 'school' },
  ], [canWrite, handleToggle])
  //#endregion

  //#region Render
  if (!page) return <Navigate to={TRAINING_PATHS.list} replace />
  const back = <Button id="btnBackToTrainingEvent" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>
  const sessionStart = attendance.data?.sessionStart ?? ''
  const eventTitle = event.data?.values.title ?? ''

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={TRAINING_ATTENDANCE_TITLE} actions={back} />
      <Show when={attendance.error}>
        <Alert tone="danger" title={TRAINING_ATTENDANCE_TITLE}>{errorMessage(attendance.error)}</Alert>
      </Show>
      <Show when={eventTitle}>
        <Text id="txtTrainingEventTitle" size="md" weight="semibold">{eventTitle}</Text>
      </Show>
      <Show when={sessionStart}>
        <Text id="txtSessionStart" size="md" weight="semibold">{`Session: ${formatDateTime(sessionStart)}`}</Text>
      </Show>
      <DataTable
        id="tblTrainingAttendance"
        columns={columns}
        data={attendance.data?.attendees ?? []}
        getRowId={(row) => String(row.userId)}
        loading={attendance.isLoading || attendance.isFetching || update.isPending}
        exportFileName="training-attendance"
        toolbarActions={canWrite ? (
          <Row gap={2}>
            <Button id="btnMarkAllAttended" size="sm" variant="outline" startIcon={<Icon as={CheckCheck} />} disabled={update.isPending} onClick={() => { handleChange(EVERY_ATTENDEE, true) }}>Mark All Attended</Button>
            <Button id="btnClearAllAttended" size="sm" variant="outline" startIcon={<Icon as={XCircle} />} disabled={update.isPending} onClick={() => { setToClear(EVERY_ATTENDEE) }}>Clear All</Button>
          </Row>
        ) : undefined}
        emptyTitle="No Registrants"
        emptyDescription="Nobody is registered for this event."
      />
      <ConfirmDialog
        id="dlgClearAttendance"
        open={toClear !== null}
        title={toClear === EVERY_ATTENDEE ? 'Clear All Attendance' : 'Clear Attendance'}
        message={toClear === EVERY_ATTENDEE
          ? 'Are you sure to clear the attendance of every registrant of this session? Their PD credit records of this session are deleted.'
          : 'Are you sure to mark this person as not attended? The PD credit record of this session is deleted.'}
        recordName={toClear !== null && toClear !== EVERY_ATTENDEE ? registrantName(toClear) : undefined}
        confirmLabel="Clear"
        tone="danger"
        loading={update.isPending}
        onConfirm={handleConfirmClear}
        onCancel={() => { setToClear(null) }}
      />
    </Stack>
  )
  //#endregion
}
