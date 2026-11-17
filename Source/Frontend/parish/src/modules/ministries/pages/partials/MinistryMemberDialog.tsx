import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRadioGroup, FormRequiredNote, FormSelect, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useMinistryOptions } from '../../hooks/useMinistries'
import { useCreateMinistryMember, useMinistryMember, useMinistryPeopleSearch, useUpdateMinistryMember } from '../../hooks/useMinistryMembers'
import type { MinistryKind, MinistryMember, MinistryMemberFormValues, MinistryOptions } from '../../types/Ministry.types'
import { MINISTRY_MEMBER_STATUS_OPTIONS, emptyMinistryMember, toMinistryMemberFormValues, toMinistryMemberInput, toMinistryMemberUpdateInput } from '../../utils/ministryUtils'
import { MINISTRY_MEMBER_STATUS, MINISTRY_PERSON_PAGE_SIZE, ministryMemberSchema } from '../../validators/Ministry.validator'

interface MemberFormProps {
  kind: MinistryKind
  ministryId: number
  establishedOn: string
  options: MinistryOptions
  /** The row to edit; undefined for an add. */
  member?: MinistryMember
  /** True when an office bearer edits from Groups (P64): the Groups actions are called and the person search names the ministry. */
  viaGroups: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the member type, the person (searched on the server among the people of that type: the parish's members, religious men and women,
 * or the diocese's pastors), the role, the date of joining, the status and, with the Exit status only, the date of exit. A refused save stays in the form.
 */
function MemberForm({ kind, ministryId, establishedOn, options, member, viaGroups, pageTitle, onClose }: MemberFormProps) {
  //#region Hooks
  const create = useCreateMinistryMember(kind, viaGroups)
  const update = useUpdateMinistryMember(kind, viaGroups)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  const initial = member ? toMinistryMemberFormValues(member) : emptyMinistryMember()
  /** The member type the chosen person belongs to: a change of type clears the person (the id would point at another table). */
  const [typeOfPerson, setTypeOfPerson] = useState(initial.personType)
  /** The option of the chosen person, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string } | undefined>(member ? { value: idToText(member.personId), label: member.personName } : undefined)
  //#endregion

  //#region Form
  const schema = useMemo(() => ministryMemberSchema(establishedOn), [establishedOn])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<MinistryMemberFormValues>({
    resolver: zodResolver(schema),
    defaultValues: initial,
  })
  const [personType, personId, dateFrom, status] = useWatch({ control, name: ['personType', 'personId', 'dateFrom', 'status'] })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const type = toPositiveInt(personType)
  const people = useMinistryPeopleSearch(kind, type === undefined ? undefined : { personType: type, search: emptyToUndefined(search), pageNumber: 1, pageSize: MINISTRY_PERSON_PAGE_SIZE, ministryId: viaGroups ? ministryId : undefined }, viaGroups)
  const found = useMemo(() => (people.data?.items ?? []).map((person) => ({ value: idToText(person.id), label: person.detail ? `${person.name} (${person.detail})` : person.name })), [people.data])
  const match = found.find((option) => option.value === personId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  const personOptions = chosen && chosen.value === personId && !match ? [chosen, ...found] : found
  const isExit = status === MINISTRY_MEMBER_STATUS.exit
  const clearPerson = useCallback(() => {
    setValue('personId', '')
    setChosen(undefined)
    setSearchText('')
    setTypeOfPerson(personType)
  }, [setValue, personType])
  //#endregion

  //#region Effects
  // A change of the member type clears the chosen person and the search (the id would point at another table).
  useClearStaleValue(typeOfPerson !== personType, true, clearPerson)
  //#endregion

  //#region Handlers
  const onValid = async (values: MinistryMemberFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, member ? await update.mutateAsync(toMinistryMemberUpdateInput(member.id, values)) : await create.mutateAsync(toMinistryMemberInput(ministryId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MinistryMemberFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Form id="formMinistryMember" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        <FormNativeSelect control={control} id="ddlMemberType" name="personType" label="Member Type" required autoFocus placeholder="Select member type" options={options.personTypes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
        <FormSelect control={control} id="ddlMember" name="personId" label="Member" required placeholder="Select member" options={personOptions} loading={people.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
        <FormSelect control={control} id="ddlRole" name="managementRoleId" label="Role" required placeholder="Select role" options={options.managementRoles.map((item) => ({ value: idToText(item.id), label: item.name }))} />
        <FormTextField control={control} id="dtpDateOfJoining" name="dateFrom" label="Date Of Joining" type="date" required placeholder="Select date of joining" min={establishedOn} max={today} />
      </FormGrid>
      <FormRadioGroup control={control} id="rdoMemberStatus" name="status" legend="Status" required inline options={[...MINISTRY_MEMBER_STATUS_OPTIONS]} />
      <Show when={isExit}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="dtpDateOfExit" name="dateTo" label="Date Of Exit" type="date" required placeholder="Select date of exit" min={dateFrom || establishedOn} max={today} />
        </FormGrid>
      </Show>
      <FormRequiredNote id="txtMemberRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveMember" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMember" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MinistryMemberDialogProps {
  kind: MinistryKind
  ministryId: number
  establishedOn: string
  open: boolean
  /** The id of the member to edit; undefined for an add. */
  editId?: number
  /** True when an office bearer edits from Groups (P64). */
  viaGroups?: boolean
  pageTitle: string
  onClose: () => void
}

/** "Add Member" / "Edit Member" of the Members card. An edit reads the row from the API first, so the dialog always shows what is stored. */
export function MinistryMemberDialog({ kind, ministryId, establishedOn, open, editId, viaGroups = false, pageTitle, onClose }: MinistryMemberDialogProps) {
  //#region Hooks
  const existing = useMinistryMember(kind, editId, viaGroups)
  const options = useMinistryOptions(kind, viaGroups)
  const waiting = (editId !== undefined && existing.isLoading) || options.isLoading
  const failure = (editId !== undefined ? existing.error : null) ?? options.error
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMinistryMember" open={open} onClose={onClose} title={editId === undefined ? 'Add Member' : 'Edit Member'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={failure}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(failure)}</Alert>
      </Show>
      <Show when={!waiting && options.data && (editId === undefined || existing.data)}>
        <MemberForm key={editId ?? 0} kind={kind} ministryId={ministryId} establishedOn={establishedOn} options={options.data ?? { managementRoles: [], personTypes: [] }} member={existing.data} viaGroups={viaGroups} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
