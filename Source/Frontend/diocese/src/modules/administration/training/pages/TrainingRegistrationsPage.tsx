import { useMemo, useState } from 'react'
import { ArrowLeft, Mail, UserMinus, UserPlus, Users } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { MultiSelect, Select, toDropdownOptions } from '@app/components/formControls'
import { Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRegisterUsers, useStaffLookup, useTrainingEventDetails, useTrainingRegistrations, useUpdateRegistration, useUpdateRegistrationSchool } from '../hooks/useTraining'
import type { TrainingRegistration } from '../types/Training.types'
import { TRAINING_PATHS, TRAINING_REGISTRATIONS_TITLE, eventIdFromState, registeredCount, registrantName, toUsersList } from '../utils/trainingUtils'
import { validateCapacity, validateSchoolChoice, validateStaffSelection } from '../validators/Training.validator'

/** A whole-school action waiting for its confirmation. */
type SchoolAction = 'add' | 'remove'

/**
 * The registrations of one training event (legacy `/training-event-list/:eventId/registrations`; here `/training-registrations` with the
 * event id in `location.state`): the registrants with their e-mail list, individual staff members added from the diocese's staff list
 * (searched in the browser: the legacy API sends the whole list), the whole staff of one school added or removed, and one person
 * unregistered (only while the person has attended no session) or a cancelled registration added back. The legacy API cannot page, so the
 * table works in the browser (client mode). The legacy API enforces no capacity, so this page refuses to add individual staff members (or
 * add a registration back) beyond the event's capacity; a whole school is added as the legacy API decides.
 */
export default function TrainingRegistrationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const eventId = eventIdFromState(useLocation().state)
  const access = useFeatureAccess(TRAINING_PATHS.list)
  const registrations = useTrainingRegistrations(eventId)
  const event = useTrainingEventDetails(eventId, eventId !== undefined)
  const staff = useStaffLookup(access.canWrite && eventId !== undefined)
  const registerUsers = useRegisterUsers()
  const updateRegistration = useUpdateRegistration()
  const updateSchool = useUpdateRegistrationSchool()
  //#endregion

  //#region States
  const [showEmails, setShowEmails] = useState(true)
  const [selectedStaff, setSelectedStaff] = useState<string[]>([])
  const [school, setSchool] = useState<string | null>(null)
  const [schoolAction, setSchoolAction] = useState<SchoolAction | null>(null)
  const [toUnregister, setToUnregister] = useState<TrainingRegistration | null>(null)
  //#endregion

  //#region Functions
  const data = registrations.data
  const schoolId = toPositiveInt(school)
  const capacity = event.data?.capacity
  const registered = registeredCount(data?.registrations ?? [])
  //#endregion

  //#region Handlers
  const handleAddStaff = () => {
    if (eventId === undefined) return
    const problem = validateStaffSelection(selectedStaff) ?? validateCapacity(capacity, registered, selectedStaff.length)
    if (problem) { notify.error(TRAINING_REGISTRATIONS_TITLE, problem); return }
    registerUsers.mutate({ eventId, usersList: toUsersList(selectedStaff) }, {
      onSuccess: (result) => { notify.result(TRAINING_REGISTRATIONS_TITLE, result); setSelectedStaff([]) },
      onError: (e) => { notify.failure(TRAINING_REGISTRATIONS_TITLE, e) },
    })
  }

  const handleAskSchool = (action: SchoolAction) => {
    const problem = validateSchoolChoice(schoolId)
    if (problem) { notify.error(TRAINING_REGISTRATIONS_TITLE, problem); return }
    setSchoolAction(action)
  }

  const handleConfirmSchool = () => {
    if (eventId === undefined || schoolId === undefined || schoolAction === null) return
    updateSchool.mutate({ eventId, organizationId: schoolId, remove: schoolAction === 'remove' }, {
      onSuccess: (result) => { notify.result(TRAINING_REGISTRATIONS_TITLE, result); setSchoolAction(null) },
      onError: (e) => { notify.failure(TRAINING_REGISTRATIONS_TITLE, e); setSchoolAction(null) },
    })
  }

  const handleConfirmUnregister = () => {
    if (eventId === undefined || toUnregister === null) return
    updateRegistration.mutate({ eventId, userId: toUnregister.userId, remove: true }, {
      onSuccess: (result) => { notify.result(TRAINING_REGISTRATIONS_TITLE, result); setToUnregister(null) },
      onError: (e) => { notify.failure(TRAINING_REGISTRATIONS_TITLE, e); setToUnregister(null) },
    })
  }

  const { mutate: reRegister } = updateRegistration
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TrainingRegistration>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'teaches', header: 'Teaches', accessorKey: 'teaches' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone', accessorKey: 'phone', enableSorting: false },
    { id: 'school', header: 'School', accessorKey: 'school' },
    { id: 'status', header: 'Status', accessorKey: 'status' },
    ...(access.canWrite && eventId !== undefined
      ? [actionsColumn<TrainingRegistration>((row) => {
          if (!row.isRegistered) {
            return [{
              key: 'add',
              id: 'menuItemAddToEvent',
              label: 'Add To Event',
              icon: <Icon as={UserPlus} />,
              onSelect: () => {
                const problem = validateCapacity(capacity, registered, 1)
                if (problem) { notify.error(TRAINING_REGISTRATIONS_TITLE, problem); return }
                reRegister({ eventId, userId: row.userId, remove: false }, {
                  onSuccess: (result) => { notify.result(TRAINING_REGISTRATIONS_TITLE, result) },
                  onError: (e) => { notify.failure(TRAINING_REGISTRATIONS_TITLE, e) },
                })
              },
            }]
          }
          return row.attendanceCount === 0
            ? [{ key: 'unregister', id: 'menuItemUnregister', label: 'Unregister', icon: <Icon as={UserMinus} />, tone: 'danger' as const, onSelect: () => { setToUnregister(row) } }]
            : []
        })]
      : []),
  ], [access.canWrite, eventId, reRegister, capacity, registered])
  //#endregion

  //#region Render
  if (eventId === undefined) return <Navigate to={TRAINING_PATHS.list} replace />
  const back = <Button id="btnBackToTrainingEvent" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(TRAINING_PATHS.edit, { state: { id: eventId } }) }}>Back</Button>
  const emails = data?.emails ?? []

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={TRAINING_REGISTRATIONS_TITLE} actions={back} />
      <Show when={registrations.error ?? staff.error}>
        <Alert tone="danger" title={TRAINING_REGISTRATIONS_TITLE}>{errorMessage(registrations.error ?? staff.error)}</Alert>
      </Show>
      <Show when={data?.eventTitle}>
        <Text id="txtTrainingEventTitle" size="md" weight="semibold">{data?.eventTitle}</Text>
      </Show>

      <PrimaryCard
        id="sectionEmailList"
        title="Email List"
        actions={<Button id="btnToggleEmailList" size="sm" variant="outline" startIcon={<Icon as={Mail} />} onClick={() => { setShowEmails(!showEmails) }}>{showEmails ? 'Hide Email List' : 'Show Email List'}</Button>}
      >
        <Show when={showEmails}>
          <Text id="txtEmailList" tone={emails.length > 0 ? 'default' : 'muted'}>{emails.length > 0 ? emails.join('; ') : 'No registrant e-mails available.'}</Text>
        </Show>
      </PrimaryCard>

      <Show when={access.canWrite}>
        <Grid cols={2}>
          <PrimaryCard id="sectionAddStaff" title="Add Staff Members">
            <Stack gap={3}>
              <Text tone="muted">Add individual staff members from any school of the diocese; more than one can be added at a time.</Text>
              <MultiSelect name="ddlStaffMembers" label="Staff Members" placeholder="Select staff members" options={toDropdownOptions(staff.data ?? [])} value={selectedStaff} onValueChange={setSelectedStaff} />
              <Row justify="end">
                <Button id="btnAddSelectedStaff" startIcon={<Icon as={UserPlus} />} loading={registerUsers.isPending} onClick={handleAddStaff}>Add Selected Staff Members</Button>
              </Row>
            </Stack>
          </PrimaryCard>
          <PrimaryCard id="sectionAddSchool" title="Whole School">
            <Stack gap={3}>
              <Text tone="muted">Add or remove every staff member of one school; a person who attended a session stays registered.</Text>
              <Select id="ddlRegistrationSchool" label="School" placeholder="Select school" options={data?.schoolOptions ?? []} value={school} onChange={setSchool} loading={registrations.isLoading} />
              <Row justify="end" wrap>
                <Button id="btnAddAllSchoolMembers" startIcon={<Icon as={Users} />} onClick={() => { handleAskSchool('add') }}>Add All School Members</Button>
                <Button id="btnRemoveAllSchoolMembers" variant="danger" startIcon={<Icon as={UserMinus} />} onClick={() => { handleAskSchool('remove') }}>Remove All School Members</Button>
              </Row>
            </Stack>
          </PrimaryCard>
        </Grid>
      </Show>

      <DataTable
        id="tblTrainingRegistrations"
        columns={columns}
        data={data?.registrations ?? []}
        getRowId={(row) => String(row.userId)}
        loading={registrations.isLoading || registrations.isFetching || updateRegistration.isPending}
        exportFileName="training-registrations"
        emptyTitle="No Registrants"
        emptyDescription="Nobody is registered for this event yet."
      />

      <ConfirmDialog
        id="dlgSchoolRegistration"
        open={schoolAction !== null}
        title={schoolAction === 'remove' ? 'Remove School Members' : 'Add School Members'}
        message={schoolAction === 'remove' ? 'Are you sure to remove every staff member of the selected school from this event?' : 'Are you sure to add every staff member of the selected school to this event?'}
        confirmLabel={schoolAction === 'remove' ? 'Remove' : 'Add'}
        tone={schoolAction === 'remove' ? 'danger' : 'primary'}
        loading={updateSchool.isPending}
        onConfirm={handleConfirmSchool}
        onCancel={() => { setSchoolAction(null) }}
      />
      <ConfirmDialog
        id="dlgUnregisterUser"
        open={toUnregister !== null}
        title="Unregister User"
        message="Are you sure to unregister this person from this event?"
        recordName={toUnregister ? registrantName(toUnregister) : undefined}
        confirmLabel="Unregister"
        tone="danger"
        loading={updateRegistration.isPending}
        onConfirm={handleConfirmUnregister}
        onCancel={() => { setToUnregister(null) }}
      />
    </Stack>
  )
  //#endregion
}
