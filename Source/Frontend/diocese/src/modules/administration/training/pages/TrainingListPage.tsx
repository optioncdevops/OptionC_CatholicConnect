import { useMemo, useState, type ReactNode } from 'react'
import { Award, CalendarDays, Eye, Pencil, Plus, Trash2, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Tabs, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import { useDeleteTrainingEvent, useTrainingEvents } from '../hooks/useTraining'
import type { TrainingEventSummary } from '../types/Training.types'
import { TRAINING_PATHS, TRAINING_TITLE } from '../utils/trainingUtils'
import { ALL_TRAINING_EVENTS, TRAINING_PERIOD_OPTIONS } from '../validators/Training.validator'
import { CertificationPeriodsTab } from './partials/CertificationPeriodsTab'

/** The two sections of the Training page. */
type TrainingTab = 'events' | 'certification'

const TRAINING_TABS: { key: TrainingTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'events', id: 'tabTrainingEvents', label: 'Training Events', icon: <Icon as={CalendarDays} /> },
  { key: 'certification', id: 'tabPdCertificationPeriods', label: 'PD Certification Periods', icon: <Icon as={Award} /> },
]

/** The Time Period options of the filter. */
const PERIOD_OPTIONS = TRAINING_PERIOD_OPTIONS.map((option) => ({ value: option.value, label: option.label }))

/**
 * The Training page of the legacy school system (legacy `/training-event-list` and `/pd-certification-periods`; menu feature 55), one
 * sidebar entry with two tabs: the diocese's training events (newest first, filtered by time period) and the staff's PD certification
 * periods. The legacy API cannot page, so both lists come whole and the tables page, sort and search in the browser (client mode). With
 * "1 Month Back" to "6 Months Back" the legacy API also drops every event whose first session is after today (Inventory E, defect 14).
 * Add, edit, delete and every change on the registration and attendance pages need Read/Write, which the Diocese API checks again; a
 * reader opens an event, its registrations and its attendance in view mode.
 */
export default function TrainingListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(TRAINING_PATHS.list)
  const remove = useDeleteTrainingEvent()
  //#endregion

  //#region States
  const [tab, setTab] = useState<TrainingTab>('events')
  const [period, setPeriod] = useState<string>(ALL_TRAINING_EVENTS)
  const [toDelete, setToDelete] = useState<TrainingEventSummary | null>(null)
  //#endregion

  //#region Functions
  const events = useTrainingEvents(toNumberOrUndefined(period) ?? -1)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(TRAINING_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(TRAINING_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TrainingEventSummary>[]>(() => [
    { id: 'title', header: 'Training', accessorKey: 'title' },
    { id: 'firstSession', header: 'First Session', accessorKey: 'firstSession', cell: ({ row }) => formatDateTime(row.original.firstSession) },
    { id: 'registrationStart', header: 'Registration Starts', accessorKey: 'registrationStart', cell: ({ row }) => formatDate(row.original.registrationStart) },
    { id: 'registrationEnd', header: 'Registration Ends', accessorKey: 'registrationEnd', cell: ({ row }) => formatDate(row.original.registrationEnd) },
    { id: 'sessions', header: 'Sessions', accessorKey: 'sessions', meta: { align: 'right' } },
    { id: 'capacity', header: 'Capacity', accessorKey: 'capacity', meta: { align: 'right' } },
    { id: 'registrations', header: 'Registrations', accessorKey: 'registrations', meta: { align: 'right' } },
    actionsColumn<TrainingEventSummary>((event) => [
      access.canWrite
        ? { key: 'edit', id: 'menuItemEditTrainingEvent', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(TRAINING_PATHS.edit, { state: { id: event.id } }) } }
        : { key: 'view', id: 'menuItemViewTrainingEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(TRAINING_PATHS.edit, { state: { id: event.id } }) } },
      { key: 'registrations', id: 'menuItemTrainingRegistrations', label: 'Registrations', icon: <Icon as={Users} />, onSelect: () => { void navigate(TRAINING_PATHS.registrations, { state: { id: event.id } }) } },
      ...(access.canWrite ? [{ key: 'delete', id: 'menuItemDeleteTrainingEvent', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(event) } }] : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={TRAINING_TITLE}
        actions={access.canWrite && tab === 'events' ? <Button id="btnAddTrainingEvent" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(TRAINING_PATHS.add) }}>Add Event</Button> : undefined}
      />
      <Tabs id="navTraining" items={TRAINING_TABS} value={tab} onChange={setTab} />
      {tab === 'events' ? (
        <Stack gap={6}>
          <FilterBar>
            <Select id="filterTimePeriod" label="Time Period" placeholder="Select time period" searchable={false} clearable={false} options={PERIOD_OPTIONS} value={period} onChange={(value) => { setPeriod(value ?? ALL_TRAINING_EVENTS) }} />
          </FilterBar>
          <Show when={events.error}>
            <Alert tone="danger" title={TRAINING_TITLE}>{errorMessage(events.error)}</Alert>
          </Show>
          <DataTable
            id="tblTrainingEvents"
            columns={columns}
            data={events.data ?? []}
            getRowId={(row) => String(row.id)}
            loading={events.isLoading || events.isFetching}
            exportFileName="training-events"
            onRowClick={(row) => { void navigate(TRAINING_PATHS.edit, { state: { id: row.id } }) }}
            emptyTitle="No Training Events Found"
            emptyDescription={access.canWrite ? 'Choose another time period, or add the first event.' : 'Choose another time period.'}
          />
        </Stack>
      ) : (
        <CertificationPeriodsTab pageTitle={TRAINING_TITLE} canWrite={access.canWrite} />
      )}
      <ConfirmDialog
        id="dlgDeleteTrainingEvent"
        open={toDelete !== null}
        title="Delete Training Event"
        message="Are you sure to delete this Training Event? Its registrations and attendance are kept."
        recordName={toDelete?.title}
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
