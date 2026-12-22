import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormRichTextEditor, FormTextField, InputField, QuickAddButton, Select } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useCongregationAssignmentJobRoles, useCongregationAssignmentOptions, useCongregationMember, useCongregationMembers, useSaveCongregationAssignment } from '../hooks/useCongregationDetails'
import type { CongregationAssignment, CongregationAssignmentFormValues } from '../types/Congregation.types'
import {
  ASSIGNMENT_KIND_EXTERNAL,
  ASSIGNMENT_KIND_INSTITUTION,
  ASSIGNMENT_KIND_OPTIONS,
  ASSIGNMENT_KIND_RESIDENCE,
  EMPTY_ASSIGNMENT,
  ROLE_OTHER_VALUE,
  congregationRecordRoute,
  isListKind,
  isPlaceKind,
  isPortalManagedForm,
  memberName,
  recordFromState,
  recordReturnTarget,
  recordStateFromLocation,
  toAssignmentFields,
  toAssignmentFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  toTargetOptions,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_ASSIGNMENT_LIMITS, congregationAssignmentSchema } from '../validators/Congregation.validator'
import { HouseQuickAddModal } from './partials/HouseQuickAddModal'

interface AssignmentFormProps {
  kind: CongregationKindConfig
  target: CongregationRecordState
  /** The member of Member Details; `undefined` on Congregation Details, where the form asks for the member. */
  member?: { id: number; firstName: string; lastName: string }
  /** The assignment to edit, or `undefined` to add one. */
  assignment?: CongregationAssignment
}

/**
 * Add Assignment and Edit Assignment (decision RC7, IN1): the member (on Congregation Details), the kind, the place of the kind (a house of the congregation, an institution of
 * the register or a parish of the diocese searched on the server, or a typed place with city and, for Other / External, the country), the role of the kind (with a note for
 * Other), Temporary with the Expected End Date, the Start Date and notes. Institution (kind 2) offers every live institution of the diocese, whoever owns it, searched on the
 * server, and its Job Role select is filled from the chosen institution's own job roles (IN32); a current Institution assignment adds the institution's staff row (IN25, server).
 * Save and Cancel return to the Assignments tab of Congregation Details or of Member Details, where the form was opened.
 */
function AssignmentForm({ kind, target, member, assignment }: AssignmentFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('assignment'))
  const canWriteHouses = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('house'))
  const save = useSaveCongregationAssignment(kind, assignment?.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [targetSearch, setTargetSearch] = useState('')
  const [memberSearch, setMemberSearch] = useState('')
  const [houseAddOpen, setHouseAddOpen] = useState(false)
  //#endregion

  //#region Form
  const needsMember = member === undefined && assignment === undefined
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting, errors } } = useForm<CongregationAssignmentFormValues>({
    mode: 'onChange',
    resolver: zodResolver(congregationAssignmentSchema(needsMember)),
    defaultValues: assignment ? toAssignmentFormValues(assignment) : EMPTY_ASSIGNMENT,
  })
  const assignmentKind = useWatch({ control, name: 'assignmentKind' })
  const roleId = useWatch({ control, name: 'roleId' })
  const targetId = useWatch({ control, name: 'targetId' })
  const isTemporary = useWatch({ control, name: 'isTemporary' })
  const debouncedTarget = useDebounce(targetSearch, appConfig.searchDebounceMs)
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const options = useCongregationAssignmentOptions(kind, target.presenceId, toPositiveInt(assignmentKind) ?? 0, assignmentKind === ASSIGNMENT_KIND_RESIDENCE ? '' : debouncedTarget)
  const isInstitution = assignmentKind === ASSIGNMENT_KIND_INSTITUTION
  const jobRoles = useCongregationAssignmentJobRoles(kind, target.presenceId, isInstitution ? toPositiveInt(targetId) ?? 0 : 0)
  const members = useCongregationMembers(kind, { ...toMemberQuery(target.presenceId, { ...INITIAL_TABLE_STATE, pageSize: 20, search: debouncedMember }, null), sortBy: 'name' })
  //#endregion

  //#region Functions
  const pageTitle = assignment ? 'Edit Assignment' : 'Add Assignment'
  const targetOptions = toTargetOptions(options.data?.targets ?? [])
  if (assignment && assignment.targetName && isListKind(String(assignment.assignmentKind)) && String(assignment.assignmentKind) === assignmentKind) {
    const current = String(assignment.houseId ?? assignment.institutionId ?? assignment.parishId ?? '')
    if (current && !targetOptions.some((option) => option.value === current)) targetOptions.unshift({ value: current, label: assignment.targetName })
  }
  const jobRoleOptions = toLookupOptions(jobRoles.data ?? [])
  if (assignment && isInstitution && String(assignment.assignmentKind) === ASSIGNMENT_KIND_INSTITUTION && String(assignment.institutionId ?? '') === targetId) {
    const currentRole = String(assignment.institutionJobRoleId ?? '')
    if (currentRole && !jobRoleOptions.some((option) => option.value === currentRole)) jobRoleOptions.unshift({ value: currentRole, label: assignment.roleName })
  }
  const goBack = () => {
    const back = recordReturnTarget(kind, 'assignment', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setValue('assignmentKind', value ?? '', { shouldDirty: true, shouldValidate: true })
    setValue('targetId', '')
    setValue('roleId', '')
    setTargetSearch('')
  }

  // The quick-added house is in the refreshed Residence places already: select it and close the dialog.
  const houseAdded = (houseId: number) => {
    setValue('targetId', idToText(houseId), { shouldDirty: true, shouldValidate: true })
    setHouseAddOpen(false)
  }

  const handleInstitutionChange = (value: string | null) => {
    setValue('targetId', value ?? '', { shouldDirty: true, shouldValidate: true })
    setValue('roleId', '')
  }

  const handleValid = async (values: CongregationAssignmentFormValues) => {
    setFormError(undefined)
    const memberId = member?.id ?? assignment?.memberId ?? toPositiveInt(values.memberId) ?? 0
    try {
      notify.result(pageTitle, await save.mutateAsync({ memberId, fields: toAssignmentFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationAssignmentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id={`form${kind.label}Assignment`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAssignment" title="Assignment">
          <FormGrid cols={3}>
            {needsMember ? (
              <FormSelect id="ddlAssignmentMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
            ) : (
              <InputField id="txtAssignmentMember" label="Member" value={memberName(member ?? assignment ?? { firstName: '', lastName: '' })} readOnly disabled />
            )}
            <Select id="ddlAssignmentKind" label="Kind" required placeholder="Select kind" options={[...ASSIGNMENT_KIND_OPTIONS]} value={assignmentKind} onChange={handleKindChange} error={errors.assignmentKind?.message} disabled={!canWrite} />
            <Show when={isInstitution}>
              <Select
                id="ddlAssignmentInstitution"
                label="Institution"
                required
                placeholder="Select institution"
                options={targetOptions}
                value={targetId}
                onChange={handleInstitutionChange}
                onSearch={setTargetSearch}
                loading={options.isFetching}
                error={errors.targetId?.message}
                disabled={!canWrite}
              />
            </Show>
            <Show when={isListKind(assignmentKind) && !isInstitution}>
              <FormSelect
                id="ddlAssignmentPlace"
                control={control}
                name="targetId"
                label={assignmentKind === ASSIGNMENT_KIND_RESIDENCE ? 'House' : 'Place'}
                required
                placeholder="Select place"
                options={targetOptions}
                onSearch={assignmentKind === ASSIGNMENT_KIND_RESIDENCE ? undefined : setTargetSearch}
                loading={options.isFetching}
                actionButton={assignmentKind === ASSIGNMENT_KIND_RESIDENCE && canWrite && canWriteHouses
                  ? <QuickAddButton id="ibtnAddAssignmentHouse" label="Add House" onClick={() => { setHouseAddOpen(true) }} disabled={isSubmitting} />
                  : undefined}
              />
            </Show>
            <Show when={isPlaceKind(assignmentKind)}>
              <FormTextField id="txtAssignmentPlaceName" control={control} name="placeName" label="Place Name" required placeholder="Enter place name" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.placeName} />
              <FormTextField id="txtAssignmentPlaceCity" control={control} name="placeCity" label="City" placeholder="Enter city" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.city} />
            </Show>
            <Show when={assignmentKind === ASSIGNMENT_KIND_EXTERNAL}>
              <FormSelect id="ddlAssignmentCountry" control={control} name="placeCountryId" label="Country" placeholder="Select country" options={toLookupOptions(options.data?.countries ?? [])} loading={options.isFetching} />
            </Show>
            <Show when={isInstitution}>
              <FormSelect id="ddlAssignmentJobRole" control={control} name="roleId" label="Job Role" required placeholder="Select job role" options={jobRoleOptions} loading={jobRoles.isFetching} />
            </Show>
            <Show when={!isInstitution}>
              <FormSelect id="ddlAssignmentRole" control={control} name="roleId" label="Role" required placeholder="Select role" options={toLookupOptions(options.data?.roles ?? [])} loading={options.isFetching} />
            </Show>
            <Show when={!isInstitution && roleId === ROLE_OTHER_VALUE}>
              <FormTextField id="txtAssignmentRoleNote" control={control} name="roleNote" label="Role Note" required placeholder="Enter role note" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.roleNote} />
            </Show>
            <FormTextField id="dtpAssignmentStartDate" control={control} name="startDate" label="Start Date" type="date" explainYearRange required autoFocus placeholder="Select start date" />
            <FormCheckbox fieldAligned id="chkAssignmentTemporary" control={control} name="isTemporary" label="Temporary" />
            <Show when={isTemporary}>
              <FormTextField id="dtpAssignmentExpectedEndDate" control={control} name="expectedEndDate" label="Expected End Date" type="date" explainYearRange required placeholder="Select expected end date" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaAssignmentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.notes} minHeight={140} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Assignment`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Assignment`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={houseAddOpen}>
        <HouseQuickAddModal kind={kind} presenceId={target.presenceId} pageTitle={pageTitle} onSaved={houseAdded} onClose={() => { setHouseAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}

/** Reads the member of Member Details (its name) before the form is shown; on Congregation Details there is none to read. */
function AssignmentFormLoader({ kind, target, assignment }: { kind: CongregationKindConfig; target: CongregationRecordState; assignment?: CongregationAssignment }) {
  const member = useCongregationMember(kind, target.memberId)
  if (target.memberId === undefined) return <AssignmentForm kind={kind} target={target} assignment={assignment} />
  if (member.isLoading) return <PageSpinner />
  if (member.error || !member.data) return <Alert tone="danger" title={assignment ? 'Edit Assignment' : 'Add Assignment'}>{errorMessage(member.error)}</Alert>
  return <AssignmentForm kind={kind} target={target} member={member.data} assignment={assignment} />
}

/**
 * The page of `/add-religious-men-congregation-assignment`, `/edit-religious-men-congregation-assignment` and their Women routes: the type and the mode from the route; the presence
 * id, the member id (from Member Details) and, on an edit, the assignment id with its row (there is no read-one call) from `location.state`.
 */
export default function CongregationAssignmentFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'assignment')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target) return <Navigate to={route.kind.path} replace />
  const assignment = route.mode === 'edit' ? recordFromState<CongregationAssignment>(target) : undefined
  if (route.mode === 'edit' && !assignment) {
    const back = recordReturnTarget(route.kind, 'assignment', target)
    return <Navigate to={back.path} state={back.state} replace />
  }
  const scoped = { presenceId: target.presenceId, memberId: target.memberId, id: assignment?.id }
  return <AssignmentFormLoader key={`${route.kind.key}-${String(scoped.presenceId)}-${String(scoped.memberId ?? 0)}-${String(scoped.id ?? 0)}`} kind={route.kind} target={scoped} assignment={assignment} />
}
