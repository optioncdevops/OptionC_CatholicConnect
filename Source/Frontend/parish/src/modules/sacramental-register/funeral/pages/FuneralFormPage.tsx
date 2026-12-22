import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useCreateFuneral, useFuneral, useFuneralMember, useFuneralMemberSearch, useFuneralOptions, useUpdateFuneral } from '../hooks/useFunerals'
import type { FuneralFormValues, FuneralMember } from '../types/Funeral.types'
import { emptyFuneral, funeralIdFromState, funeralMemberLabel, funeralMemberValues, toFuneralFormValues, toFuneralInput, toFuneralUpdateInput } from '../utils/funeralUtils'
import { FUNERAL_FIELD_LIMITS, FUNERAL_MEMBER_PAGE_SIZE, funeralSchema } from '../validators/Funeral.validator'

const PAGE_TITLE = 'Bereavement And Funerals Details'

/**
 * Add (`/add-funeral`) and edit (`/edit-funeral`, the id in `location.state`) a funeral entry of the signed-in user's parish. The deceased is a member of the
 * parish chosen in the Member select (searched on the server; choosing one fills the names) or a non-member typed in (decision P30). Saving the funeral of a
 * member marks the member and the member's sign-in account inactive; deleting it, or moving it to another person, makes them active again (decision P31, done
 * by the API). The Funeral Id is typed only when the parish types its codes; otherwise the server gives it, and it never changes. The place of the funeral and
 * the minister start as the parish name and the pastor. Cancel and a saved form return to the list.
 */
export default function FuneralFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/funerals')
  const isEdit = location.pathname === '/edit-funeral'
  const id = isEdit ? funeralIdFromState(location.state) : undefined
  const existing = useFuneral(id)
  const options = useFuneralOptions()
  const create = useCreateFuneral()
  const update = useUpdateFuneral()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  /** The member whose data was last copied into the form (each member chosen; the stored member of an edit is not re-read). */
  const [appliedMember, setAppliedMember] = useState<FuneralMember>()
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Form
  const codeRequired = !isEdit && options.data?.isAutomaticCode === false
  const schema = useMemo(() => funeralSchema(codeRequired), [codeRequired])
  const stored = useMemo(() => (isEdit ? (existing.data ? toFuneralFormValues(existing.data) : undefined) : (options.data ? emptyFuneral(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<FuneralFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFuneral(),
    values: stored,
  })
  const [memberId, dateOfDeath] = useWatch({ control, name: ['memberId', 'dateOfDeath'] })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useFuneralMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: FUNERAL_MEMBER_PAGE_SIZE }, access.canWrite)
  const chosenMemberId = toPositiveInt(memberId)
  const member = useFuneralMember(chosenMemberId !== undefined && chosenMemberId !== (appliedMember?.id ?? existing.data?.memberId ?? undefined) ? chosenMemberId : undefined)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && existing.data?.memberId && chosen === undefined) setChosen({ value: idToText(existing.data.memberId), label: funeralMemberLabel(existing.data) })
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  const applyMember = useCallback(() => {
    if (!member.data) return
    const values = funeralMemberValues(member.data)
    setValue('firstName', values.firstName, { shouldDirty: true })
    setValue('middleName', values.middleName, { shouldDirty: true })
    setValue('lastName', values.lastName, { shouldDirty: true })
    setAppliedMember(member.data)
  }, [member.data, setValue])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/funerals') }
  //#endregion

  //#region Effects
  // A member chosen in the select fills the names once its data has arrived.
  useClearStaleValue(member.data !== undefined && member.data.id !== appliedMember?.id, true, applyMember)
  //#endregion

  //#region Handlers
  const handleValid = async (values: FuneralFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toFuneralInput(values)) : await update.mutateAsync(toFuneralUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FuneralFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/funerals" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const codeShown = isEdit || !options.data.isAutomaticCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formFuneral" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Deceased" description="Choose a member of the parish (the member and the sign-in account become inactive), or leave Member empty and type the details of a non-member.">
          <FormGrid cols={4} compact>
            <Show when={access.canWrite}>
              <FormSelect control={control} id="ddlMember" name="memberId" label="Member" placeholder="Select member" options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
            </Show>
            <Show when={codeShown}>
              <FormTextField control={control} id="txtFuneralCode" name="code" label="Funeral Code" required={codeRequired} disabled={isEdit} placeholder="Enter funeral code" maxLength={FUNERAL_FIELD_LIMITS.code} />
            </Show>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={FUNERAL_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={FUNERAL_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={FUNERAL_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtSpouseName" name="spouseName" label="Spouse Name" placeholder="Enter spouse name" maxLength={FUNERAL_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionDeath" title="Death And Burial">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="dtpDateOfDeath" name="dateOfDeath" label="Date Of Death" type="date" required placeholder="Select date of death" max={today} />
            <FormTextField control={control} id="txtPlaceOfDeath" name="placeOfDeath" label="Place Of Death" required placeholder="Enter place of death" maxLength={FUNERAL_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtCauseOfDeath" name="causeOfDeath" label="Cause Of Death" placeholder="Enter cause of death" maxLength={FUNERAL_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtPlace" name="place" label="Place Of Funeral" required placeholder="Enter place of funeral" maxLength={FUNERAL_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="dtpBurialDate" name="burialDate" label="Date Of Burial" type="date" required placeholder="Select date of burial" min={dateOfDeath || undefined} max={today} />
            <FormTextField control={control} id="txtBurialPlace" name="burialPlace" label="Burial Place" placeholder="Enter burial place" maxLength={FUNERAL_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMinisterName" name="ministerName" label="Minister" required placeholder="Enter minister" maxLength={FUNERAL_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRegister" title="Register">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBookNumber" name="bookNumber" label="Book Number" placeholder="Enter book number" maxLength={FUNERAL_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtBookPage" name="bookPage" label="Page Number" placeholder="Enter page number" maxLength={FUNERAL_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtEntryNumber" name="entryNumber" label="Entry Number" placeholder="Enter entry number" maxLength={FUNERAL_FIELD_LIMITS.book} />
          </FormGrid>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaNotations" name="notations" label="Notations" placeholder="Enter notations" rows={3} maxLength={FUNERAL_FIELD_LIMITS.notations} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={FUNERAL_FIELD_LIMITS.remarks} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveFuneral" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelFuneral" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
