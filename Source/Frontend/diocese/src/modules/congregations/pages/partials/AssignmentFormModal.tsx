import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { FormCheckbox, FormSelect, FormTextarea, FormTextField, Select, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCongregationAssignmentOptions, useCongregationMembers, useSaveCongregationAssignment } from '../../hooks/useCongregationDetails'
import type { CongregationAssignment, CongregationAssignmentFormValues } from '../../types/Congregation.types'
import {
  ASSIGNMENT_KIND_EXTERNAL,
  ASSIGNMENT_KIND_OPTIONS,
  ASSIGNMENT_KIND_RESIDENCE,
  EMPTY_ASSIGNMENT,
  ROLE_OTHER_VALUE,
  isListKind,
  isPlaceKind,
  memberName,
  toAssignmentFields,
  toAssignmentFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  toTargetOptions,
  type CongregationKindConfig,
} from '../../utils/congregationUtils'
import { CONGREGATION_ASSIGNMENT_LIMITS, congregationAssignmentSchema } from '../../validators/Congregation.validator'

export interface AssignmentFormModalProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The member of the Member Details page; `undefined` on Congregation Details, where the dialog asks for the member. */
  member?: { id: number; firstName: string; lastName: string }
  /** The assignment to edit, or `undefined` to add one. */
  assignment?: CongregationAssignment
  onClose: () => void
}

/**
 * The Add Assignment and Edit Assignment dialog (decision RC7): the member (on Congregation Details), the kind, the place of the kind (a house of the congregation, a work, a
 * parish institution or a parish of the diocese searched on the server, or a typed place with city and, for Other / External, the country), the role of the kind (with a note for
 * Other), Temporary with the Expected End Date, the Start Date and notes. Congregation Work (RC5) offers the works of every congregation of the diocese, searched on the server.
 * It closes after a successful save.
 */
export function AssignmentFormModal({ kind, presenceId, member, assignment, onClose }: AssignmentFormModalProps) {
  //#region States
  const [targetSearch, setTargetSearch] = useState('')
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const needsMember = member === undefined && assignment === undefined
  const { control, handleSubmit, setValue } = useForm<CongregationAssignmentFormValues>({
    resolver: zodResolver(congregationAssignmentSchema(needsMember)),
    defaultValues: assignment ? toAssignmentFormValues(assignment) : EMPTY_ASSIGNMENT,
  })
  const assignmentKind = useWatch({ control, name: 'assignmentKind' })
  const roleId = useWatch({ control, name: 'roleId' })
  const isTemporary = useWatch({ control, name: 'isTemporary' })
  //#endregion

  //#region Hooks
  const debouncedTarget = useDebounce(targetSearch, appConfig.searchDebounceMs)
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveCongregationAssignment(kind, assignment?.id)
  const options = useCongregationAssignmentOptions(kind, presenceId, toPositiveInt(assignmentKind) ?? 0, assignmentKind === ASSIGNMENT_KIND_RESIDENCE ? '' : debouncedTarget)
  const members = useCongregationMembers(kind, { ...toMemberQuery(presenceId, { ...INITIAL_TABLE_STATE, pageSize: 20, search: debouncedMember }, null), sortBy: 'name' })
  //#endregion

  //#region Functions
  const targetOptions = toTargetOptions(options.data?.targets ?? [])
  if (assignment && assignment.targetName && isListKind(String(assignment.assignmentKind)) && String(assignment.assignmentKind) === assignmentKind) {
    const current = String(assignment.houseId ?? assignment.workId ?? assignment.parishInstitutionId ?? assignment.parishId ?? '')
    if (current && !targetOptions.some((option) => option.value === current)) targetOptions.unshift({ value: current, label: assignment.targetName })
  }
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setValue('assignmentKind', value ?? '')
    setValue('targetId', '')
    setValue('roleId', '')
    setTargetSearch('')
  }

  const onValid = (values: CongregationAssignmentFormValues) => {
    const memberId = member?.id ?? assignment?.memberId ?? toPositiveInt(values.memberId) ?? 0
    save.mutate({ memberId, fields: toAssignmentFields(values) }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationAssignmentFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${assignment ? 'Edit' : 'Add'}${kind.label}Assignment`}
      open
      onClose={onClose}
      title={assignment ? 'Edit Assignment' : 'Add Assignment'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}Assignment`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Assignment`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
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
        <Show when={isListKind(assignmentKind)}>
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
          />
        </Show>
        <Show when={isPlaceKind(assignmentKind)}>
          <FormTextField id="txtAssignmentPlaceName" control={control} name="placeName" label="Place Name" required placeholder="Enter place name" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.placeName} />
          <FormTextField id="txtAssignmentPlaceCity" control={control} name="placeCity" label="City" placeholder="Enter city" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.city} />
        </Show>
        <Show when={assignmentKind === ASSIGNMENT_KIND_EXTERNAL}>
          <FormSelect id="ddlAssignmentCountry" control={control} name="placeCountryId" label="Country" placeholder="Select country" options={toLookupOptions(options.data?.countries ?? [])} loading={options.isFetching} />
        </Show>
        <FormSelect id="ddlAssignmentRole" control={control} name="roleId" label="Role" required placeholder="Select role" searchable={false} options={toLookupOptions(options.data?.roles ?? [])} loading={options.isFetching} />
        <Show when={roleId === ROLE_OTHER_VALUE}>
          <FormTextField id="txtAssignmentRoleNote" control={control} name="roleNote" label="Role Note" required placeholder="Enter role note" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.roleNote} />
        </Show>
        <FormTextField id="dtpAssignmentStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
        <FormCheckbox id="chkAssignmentTemporary" control={control} name="isTemporary" label="Temporary" />
        <Show when={isTemporary}>
          <FormTextField id="dtpAssignmentExpectedEndDate" control={control} name="expectedEndDate" label="Expected End Date" type="date" required placeholder="Select expected end date" />
        </Show>
        <FormTextarea id="txtaAssignmentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
