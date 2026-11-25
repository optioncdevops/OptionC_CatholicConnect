import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { FormCheckbox, FormSelect, FormTextarea, FormTextField, Select, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAssignmentOptions, useMembers, useSaveAssignment } from '../hooks/useMembers'
import type { Assignment, AssignmentFormValues, MemberRef } from '../types/Member.types'
import {
  ASSIGNMENT_KIND_EXTERNAL,
  ASSIGNMENT_KIND_OPTIONS,
  EMPTY_ASSIGNMENT,
  ROLE_OTHER_VALUE,
  isListKind,
  isPlaceKind,
  isSearchedKind,
  memberName,
  needsApproval,
  targetIdOf,
  targetLabel,
  toAssignmentFields,
  toAssignmentFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  toTargetOptions,
} from '../utils/memberUtils'
import { ASSIGNMENT_FIELD_LIMITS, assignmentSchema } from '../validators/Member.validator'

/** The number of members one search of the Member select returns. */
const MEMBER_SEARCH_PAGE_SIZE = 20

export interface AssignmentFormModalProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The member of the Member Details page; `undefined` on the Assignments page, where the dialog asks for the member. */
  member?: MemberRef
  /** The assignment to edit, or `undefined` to add one. */
  assignment?: Assignment
  onClose: () => void
}

/**
 * The Add Assignment and Edit Assignment dialog (Provincial only): the member (on the Assignments page), the kind, the place of the kind (a house or a work of the
 * member's presence, a parish institution or a parish of its diocese searched on the server, or a typed place with city and, for Other / External, the country),
 * the role of the kind (with a note for Other), Temporary with the Expected End Date, the Start Date and notes. Kinds 3 to 5 start Pending until the diocese
 * approves (RC19); the dialog says so. It closes after a successful save.
 */
export function AssignmentFormModal({ pageTitle, member, assignment, onClose }: AssignmentFormModalProps) {
  //#region States
  const [targetSearch, setTargetSearch] = useState('')
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const needsMember = member === undefined && assignment === undefined
  const { control, handleSubmit, setValue } = useForm<AssignmentFormValues>({
    resolver: zodResolver(assignmentSchema(needsMember)),
    defaultValues: assignment ? toAssignmentFormValues(assignment) : EMPTY_ASSIGNMENT,
  })
  const [assignmentKind, roleId, isTemporary, memberId] = useWatch({ control, name: ['assignmentKind', 'roleId', 'isTemporary', 'memberId'] })
  //#endregion

  //#region Hooks
  const debouncedTarget = useDebounce(targetSearch, appConfig.searchDebounceMs)
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveAssignment(assignment?.id)
  const members = useMembers({ ...toMemberQuery({ ...INITIAL_TABLE_STATE, pageSize: MEMBER_SEARCH_PAGE_SIZE, search: debouncedMember }, null, null, null), sortBy: 'name' })
  //#endregion

  //#region Functions
  const chosen = members.data?.items.find((row) => String(row.id) === memberId)
  const presenceId = member?.presenceId ?? assignment?.presenceId ?? chosen?.presenceId ?? 0
  const options = useAssignmentOptions(presenceId, toPositiveInt(assignmentKind) ?? 0, isSearchedKind(assignmentKind) ? debouncedTarget : '')
  const targetOptions = toTargetOptions(options.data?.targets ?? [])
  const current = assignment ? targetIdOf(assignment) : null
  if (assignment && current !== null && assignment.targetName && String(assignment.assignmentKind) === assignmentKind && !targetOptions.some((option) => option.value === String(current))) {
    targetOptions.unshift({ value: String(current), label: assignment.targetName })
  }
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setValue('assignmentKind', value ?? '')
    setValue('targetId', '')
    setValue('roleId', '')
    setTargetSearch('')
  }

  const onValid = (values: AssignmentFormValues) => {
    const target = member?.id ?? assignment?.memberId ?? toPositiveInt(values.memberId) ?? 0
    save.mutate({ memberId: target, fields: toAssignmentFields(values) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<AssignmentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${assignment ? 'Edit' : 'Add'}Assignment`}
      open
      onClose={onClose}
      title={assignment ? 'Edit Assignment' : 'Add Assignment'}
      footer={(
        <>
          <Button id="btnSaveAssignment" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelAssignment" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        {needsMember ? (
          <FormSelect id="ddlAssignmentMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
        ) : (
          <InputField id="txtAssignmentMember" label="Member" value={memberName(member ?? assignment ?? { firstName: '', lastName: '' })} readOnly disabled />
        )}
        <Select id="ddlAssignmentKind" label="Kind" required placeholder="Select kind" searchable={false} options={[...ASSIGNMENT_KIND_OPTIONS]} value={assignmentKind} onChange={handleKindChange} />
        <Show when={needsApproval(assignmentKind)}>
          <Text id="txtAssignmentApprovalNote" tone="muted" size="sm">This assignment is sent to the diocese and stays Pending until the diocese approves it.</Text>
        </Show>
        <Show when={isListKind(assignmentKind)}>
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
        <FormSelect id="ddlAssignmentRole" control={control} name="roleId" label="Role" required placeholder="Select role" searchable={false} options={toLookupOptions(options.data?.roles ?? [])} loading={options.isFetching} />
        <Show when={roleId === ROLE_OTHER_VALUE}>
          <FormTextField id="txtAssignmentRoleNote" control={control} name="roleNote" label="Role Note" required placeholder="Enter role note" maxLength={ASSIGNMENT_FIELD_LIMITS.roleNote} />
        </Show>
        <FormTextField id="dtpAssignmentStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
        <FormCheckbox id="chkAssignmentTemporary" control={control} name="isTemporary" label="Temporary" />
        <Show when={isTemporary}>
          <FormTextField id="dtpAssignmentExpectedEndDate" control={control} name="expectedEndDate" label="Expected End Date" type="date" required placeholder="Select expected end date" />
        </Show>
        <FormTextarea id="txtaAssignmentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={ASSIGNMENT_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
