import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormRequiredNote, FormSwitch, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useCreateInstitutionMember, useInstitutionMember, usePeopleSearch, useUpdateInstitutionMember } from '../../hooks/useInstitutionMembers'
import type { InstitutionMember, InstitutionMemberFormValues, InstitutionOptions } from '../../types/Institution.types'
import { emptyInstitutionMember, toInstitutionMemberFormValues, toInstitutionMemberInput, toInstitutionMemberUpdateInput } from '../../utils/institutionUtils'
import { PERSON_SEARCH_PAGE_SIZE, institutionMemberSchema } from '../../validators/Institution.validator'

interface MemberFormProps {
  institutionId: number
  establishedOn: string
  options: InstitutionOptions
  /** The row to edit; undefined for an add. */
  member?: InstitutionMember
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the member type, the person (searched on the server among the people of that type: the parish's members, religious men and women,
 * or the diocese's pastors), the role, the dates and the status. A refused save stays in the form.
 */
function MemberForm({ institutionId, establishedOn, options, member, pageTitle, onClose }: MemberFormProps) {
  //#region Hooks
  const create = useCreateInstitutionMember()
  const update = useUpdateInstitutionMember()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  const initial = member ? toInstitutionMemberFormValues(member) : emptyInstitutionMember()
  /** The member type the chosen person belongs to: a change of type clears the person (the id would point at another table). */
  const [typeOfPerson, setTypeOfPerson] = useState(initial.personType)
  /** The option of the chosen person, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string } | undefined>(member ? { value: idToText(member.personId), label: member.personName } : undefined)
  //#endregion

  //#region Form
  const schema = useMemo(() => institutionMemberSchema(establishedOn), [establishedOn])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<InstitutionMemberFormValues>({
    resolver: zodResolver(schema),
    defaultValues: initial,
  })
  const [personType, personId, dateFrom] = useWatch({ control, name: ['personType', 'personId', 'dateFrom'] })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const type = toPositiveInt(personType)
  const people = usePeopleSearch(type === undefined ? undefined : { personType: type, search: emptyToUndefined(search), pageNumber: 1, pageSize: PERSON_SEARCH_PAGE_SIZE })
  const found = useMemo(() => (people.data?.items ?? []).map((person) => ({ value: idToText(person.id), label: person.detail ? `${person.name} (${person.detail})` : person.name })), [people.data])
  const match = found.find((option) => option.value === personId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  const personOptions = chosen && chosen.value === personId && !match ? [chosen, ...found] : found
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
  const onValid = async (values: InstitutionMemberFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, member ? await update.mutateAsync(toInstitutionMemberUpdateInput(member.id, values)) : await create.mutateAsync(toInstitutionMemberInput(institutionId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InstitutionMemberFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Form id="formInstitutionMember" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        <FormSelect control={control} id="ddlMemberType" name="personType" label="Member Type" required placeholder="Select member type" options={options.personTypes.map((item) => ({ value: idToText(item.id), label: item.name }))} />
        <FormSelect control={control} id="ddlMember" name="personId" label="Member" required placeholder="Select member" options={personOptions} loading={people.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
        <FormSelect control={control} id="ddlRole" name="managementRoleId" label="Role" required placeholder="Select role" options={options.managementRoles.map((item) => ({ value: idToText(item.id), label: item.name }))} />
        <FormTextField control={control} id="dtpDateFrom" name="dateFrom" label="Date From" type="date" required placeholder="Select date from" min={establishedOn} max={today} />
        <FormTextField control={control} id="dtpDateTo" name="dateTo" label="Date To" type="date" placeholder="Select date to" min={dateFrom || establishedOn} max={today} />
      </FormGrid>
      <FormSwitch fieldAligned control={control} id="chkMemberActive" name="isActive" label="Active" description="An inactive office bearer stays in the list as a past holder." />
      <FormRequiredNote id="txtMemberRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveMember" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMember" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MemberDialogProps {
  institutionId: number
  establishedOn: string
  options: InstitutionOptions
  open: boolean
  /** The id of the office bearer to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add Member" / "Edit Member" of the Members card (legacy dialog). An edit reads the row from the API first, so the dialog always shows what is stored. */
export function MemberDialog({ institutionId, establishedOn, options, open, editId, pageTitle, onClose }: MemberDialogProps) {
  //#region Hooks
  const existing = useInstitutionMember(editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgInstitutionMember" open={open} onClose={onClose} title={editId === undefined ? 'Add Member' : 'Edit Member'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <MemberForm key={editId ?? 0} institutionId={institutionId} establishedOn={establishedOn} options={options} member={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
