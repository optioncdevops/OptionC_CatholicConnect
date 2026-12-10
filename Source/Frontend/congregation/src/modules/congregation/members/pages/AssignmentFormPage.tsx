import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField, InputField, Select } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignmentJobRoles, useAssignmentOptions, useMember, useMemberAssignment, useMembers, useSaveAssignment } from '../hooks/useMembers'
import type { Assignment, AssignmentFormValues, MemberRecordState, MemberRef } from '../types/Member.types'
import {
  ASSIGNMENT_KIND_EXTERNAL,
  ASSIGNMENT_KIND_INSTITUTION,
  ASSIGNMENT_KIND_OPTIONS,
  EMPTY_ASSIGNMENT,
  MEMBER_PATHS,
  ROLE_OTHER_VALUE,
  isListKind,
  isPlaceKind,
  isSearchedKind,
  memberName,
  memberRecordFromState,
  memberRecordReturn,
  needsApproval,
  targetIdOf,
  targetLabel,
  toAssignmentFields,
  toAssignmentFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  toMemberRef,
  toTargetOptions,
} from '../utils/memberUtils'
import { ASSIGNMENT_FIELD_LIMITS, assignmentSchema } from '../validators/Member.validator'

/** The number of members one search of the Member select returns. */
const MEMBER_SEARCH_PAGE_SIZE = 20

interface AssignmentFormProps {
  /** The member of the assignment (opened from Member Details); `undefined` on a new assignment from the Assignments page, where the form asks for the member. */
  member?: MemberRef
  /** The assignment to edit, or `undefined` to add one. */
  assignment?: Assignment
  /** What the page received: where Save and Cancel return to. */
  record: MemberRecordState
}

/** The form, once the member and the edited assignment (if any) are read. */
function AssignmentForm({ member, assignment, record }: AssignmentFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const pageTitle = assignment ? 'Edit Assignment' : 'Add Assignment'
  const [formError, setFormError] = useState<string>()
  const [targetSearch, setTargetSearch] = useState('')
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const needsMember = member === undefined && assignment === undefined
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty, errors } } = useForm<AssignmentFormValues>({
    resolver: zodResolver(assignmentSchema(needsMember)),
    defaultValues: assignment ? toAssignmentFormValues(assignment) : EMPTY_ASSIGNMENT,
  })
  const [assignmentKind, roleId, isTemporary, memberId, targetId] = useWatch({ control, name: ['assignmentKind', 'roleId', 'isTemporary', 'memberId', 'targetId'] })
  //#endregion

  //#region Functions
  const debouncedTarget = useDebounce(targetSearch, appConfig.searchDebounceMs)
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveAssignment(assignment?.id)
  const members = useMembers({ ...toMemberQuery({ ...INITIAL_TABLE_STATE, pageSize: MEMBER_SEARCH_PAGE_SIZE, search: debouncedMember }, null, null, null), sortBy: 'name' })
  const chosen = members.data?.items.find((row) => String(row.id) === memberId)
  const presenceId = member?.presenceId ?? assignment?.presenceId ?? chosen?.presenceId ?? 0
  const options = useAssignmentOptions(presenceId, toPositiveInt(assignmentKind) ?? 0, isSearchedKind(assignmentKind) ? debouncedTarget : '')
  const targetOptions = toTargetOptions(options.data?.targets ?? [])
  const current = assignment ? targetIdOf(assignment) : null
  if (assignment && current !== null && assignment.targetName && String(assignment.assignmentKind) === assignmentKind && !targetOptions.some((option) => option.value === String(current))) {
    targetOptions.unshift({ value: String(current), label: assignment.targetName })
  }
  const isInstitution = assignmentKind === ASSIGNMENT_KIND_INSTITUTION
  const jobRoles = useAssignmentJobRoles(presenceId, isInstitution ? toPositiveInt(targetId) ?? 0 : 0)
  const jobRoleOptions = toLookupOptions(jobRoles.data ?? [])
  if (assignment && isInstitution && String(assignment.assignmentKind) === ASSIGNMENT_KIND_INSTITUTION && String(assignment.institutionId ?? '') === targetId) {
    const currentRole = String(assignment.institutionJobRoleId ?? '')
    if (currentRole && !jobRoleOptions.some((option) => option.value === currentRole)) jobRoleOptions.unshift({ value: currentRole, label: assignment.roleName })
  }
  const goBack = () => {
    const back = memberRecordReturn(record, MEMBER_PATHS.assignments)
    void navigate(back.path, back.state ? { state: back.state } : undefined)
  }
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setValue('assignmentKind', value ?? '', { shouldDirty: true })
    setValue('targetId', '')
    setValue('roleId', '')
    setTargetSearch('')
  }

  const handleInstitutionChange = (value: string | null) => {
    setValue('targetId', value ?? '', { shouldDirty: true, shouldValidate: true })
    setValue('roleId', '')
  }

  const handleValid = async (values: AssignmentFormValues) => {
    setFormError(undefined)
    const target = member?.id ?? assignment?.memberId ?? toPositiveInt(values.memberId) ?? 0
    try {
      notify.result(pageTitle, await save.mutateAsync({ memberId: target, fields: toAssignmentFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AssignmentFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formAssignment" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAssignment" title="Assignment">
          <Show when={needsApproval(assignmentKind)}>
            <Text id="txtAssignmentApprovalNote" tone="muted" size="sm">This assignment is sent to the diocese and stays Pending until the diocese approves it.</Text>
          </Show>
          <Show when={isInstitution}>
            <Text id="txtAssignmentInstitutionNote" tone="muted" size="sm">An assignment to an institution your congregation does not own is sent to the diocese and stays Pending until the diocese approves it; the member is added to the institution's staff once it is current and approved.</Text>
          </Show>
          <FormGrid cols={2}>
            {needsMember ? (
              <FormSelect id="ddlAssignmentMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
            ) : (
              <InputField id="txtAssignmentMember" label="Member" value={memberName(member ?? assignment ?? { firstName: '', lastName: '' })} readOnly disabled />
            )}
            <Select id="ddlAssignmentKind" label="Kind" required placeholder="Select kind" searchable={false} options={[...ASSIGNMENT_KIND_OPTIONS]} value={assignmentKind} onChange={handleKindChange} />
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
                disabled={presenceId === 0}
              />
            </Show>
            <Show when={isListKind(assignmentKind) && !isInstitution}>
              <FormSelect
                id="ddlAssignmentPlace"
                control={control}
                name="targetId"
                label={targetLabel(assignmentKind)}
                required
                placeholder="Select place"
                options={targetOptions}
                onSearch={isSearchedKind(assignmentKind) ? setTargetSearch : undefined}
                loading={options.isFetching}
                disabled={presenceId === 0}
              />
            </Show>
            <Show when={isPlaceKind(assignmentKind)}>
              <FormTextField id="txtAssignmentPlaceName" control={control} name="placeName" label="Place Name" required placeholder="Enter place name" maxLength={ASSIGNMENT_FIELD_LIMITS.placeName} />
              <FormTextField id="txtAssignmentPlaceCity" control={control} name="placeCity" label="City" placeholder="Enter city" maxLength={ASSIGNMENT_FIELD_LIMITS.city} />
            </Show>
            <Show when={assignmentKind === ASSIGNMENT_KIND_EXTERNAL}>
              <FormSelect id="ddlAssignmentCountry" control={control} name="placeCountryId" label="Country" placeholder="Select country" options={toLookupOptions(options.data?.countries ?? [])} loading={options.isFetching} />
            </Show>
            <Show when={isInstitution}>
              <FormSelect id="ddlAssignmentJobRole" control={control} name="roleId" label="Job Role" required placeholder="Select job role" searchable={false} options={jobRoleOptions} loading={jobRoles.isFetching} />
            </Show>
            <Show when={!isInstitution}>
              <FormSelect id="ddlAssignmentRole" control={control} name="roleId" label="Role" required placeholder="Select role" searchable={false} options={toLookupOptions(options.data?.roles ?? [])} loading={options.isFetching} />
            </Show>
            <Show when={!isInstitution && roleId === ROLE_OTHER_VALUE}>
              <FormTextField id="txtAssignmentRoleNote" control={control} name="roleNote" label="Role Note" required placeholder="Enter role note" maxLength={ASSIGNMENT_FIELD_LIMITS.roleNote} />
            </Show>
            <FormTextField id="dtpAssignmentStartDate" control={control} name="startDate" label="Start Date" type="date" required autoFocus placeholder="Select start date" />
          </FormGrid>
          <FormCheckbox id="chkAssignmentTemporary" control={control} name="isTemporary" label="Temporary" />
          <Show when={isTemporary}>
            <FormGrid cols={2}>
              <FormTextField id="dtpAssignmentExpectedEndDate" control={control} name="expectedEndDate" label="Expected End Date" type="date" required placeholder="Select expected end date" />
            </FormGrid>
          </Show>
          <FormTextarea id="txtaAssignmentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={ASSIGNMENT_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveAssignment" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAssignment" variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add Assignment (`/add-assignment`) and Edit Assignment (`/edit-assignment`), Provincial only ("only the Provincial assigns", README 10.1): `location.state` carries
 * `{ memberId, id, tab }` (`MemberRecordState`). The form holds the member (asked for on a new assignment from the Assignments page), the kind, the place of the
 * kind (a house of the member's presence, an institution of the register or a parish of its diocese searched on the server, or a typed place with city and, for
 * Other / External, the country), the role of the kind (with a note for Other; for Institution the Job Role select is filled from the chosen institution's own job
 * roles, IN32), Start Date, Temporary with the Expected End Date and notes. Kinds 4 and 5, and an Institution the congregation does not own, start Pending until
 * the diocese approves (RC19); the page says so. Save and Cancel return to the Assignments page, or to the Assignments tab of Member Details.
 */
export default function AssignmentFormPage() {
  const { pathname, state } = useLocation()
  const access = useFeatureAccess(PORTAL_PATHS.assignments)
  const role = usePortalRole()
  const isEdit = pathname === MEMBER_PATHS.editAssignment
  const record = memberRecordFromState(state)
  const member = useMember(isEdit ? undefined : record.memberId)
  const existing = useMemberAssignment(isEdit ? record.memberId : undefined, isEdit ? record.id : undefined)
  const back = memberRecordReturn(record, MEMBER_PATHS.assignments)
  const leave = <Navigate to={back.path} state={back.state} replace />
  if (!access.canWrite || !role.isProvincial) return leave
  if (isEdit) {
    if (record.memberId === undefined || record.id === undefined) return leave
    if (existing.isLoading) return <PageSpinner />
    if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Assignment">{errorMessage(existing.error)}</Alert>
    return <AssignmentForm key={existing.data.id} assignment={existing.data} record={record} />
  }
  if (record.memberId === undefined) return <AssignmentForm record={record} />
  if (member.isLoading) return <PageSpinner />
  if (member.error || !member.data) return <Alert tone="danger" title="Add Assignment">{errorMessage(member.error)}</Alert>
  return <AssignmentForm key={member.data.id} member={toMemberRef(member.data)} record={record} />
}
