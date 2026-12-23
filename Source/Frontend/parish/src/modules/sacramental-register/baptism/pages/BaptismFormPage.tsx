import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useBaptism, useBaptismMember, useBaptismMemberSearch, useBaptismOptions, useCreateBaptism, useUpdateBaptism } from '../hooks/useBaptisms'
import type { BaptismFormValues } from '../types/Baptism.types'
import { GENDER_OPTIONS, baptismIdFromState, emptyBaptism, memberLabel, memberValues, toBaptismFormValues, toBaptismInput, toBaptismUpdateInput } from '../utils/baptismUtils'
import { BAPTISM_FIELD_LIMITS, MEMBER_SEARCH_PAGE_SIZE, baptismSchema } from '../validators/Baptism.validator'

const PAGE_TITLE = 'Baptism Details'

/**
 * Add (`/add-baptism`) and edit (`/edit-baptism`, the id in `location.state`) a baptism entry of the signed-in user's parish. The person is a member of the
 * parish chosen in the Member select (searched on the server; choosing one fills the names, gender and date of birth) or a non-member typed in (decision
 * P30). The Baptism Id is typed only when the parish types its codes; otherwise the server gives it, and it never changes. The place and the minister start
 * as the parish name and the pastor. Cancel and a saved form return to the list.
 */
export default function BaptismFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/baptism')
  const isEdit = location.pathname === '/edit-baptism'
  const id = isEdit ? baptismIdFromState(location.state) : undefined
  const existing = useBaptism(id)
  const options = useBaptismOptions()
  const create = useCreateBaptism()
  const update = useUpdateBaptism()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  /** The member whose names were last copied into the form: the stored member of an edit, then each member chosen. */
  const [appliedMemberId, setAppliedMemberId] = useState<number>()
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Form
  const codeRequired = !isEdit && options.data?.isAutomaticCode === false
  const schema = useMemo(() => baptismSchema(codeRequired), [codeRequired])
  const stored = useMemo(() => (isEdit ? (existing.data ? toBaptismFormValues(existing.data) : undefined) : (options.data ? emptyBaptism(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<BaptismFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyBaptism(),
    values: stored,
  })
  const [memberId, dateOfBirth] = useWatch({ control, name: ['memberId', 'dateOfBirth'] })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useBaptismMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: MEMBER_SEARCH_PAGE_SIZE }, access.canWrite)
  const chosenMemberId = toPositiveInt(memberId)
  const member = useBaptismMember(chosenMemberId !== undefined && chosenMemberId !== (appliedMemberId ?? existing.data?.memberId ?? undefined) ? chosenMemberId : undefined)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && existing.data?.memberId && chosen === undefined) setChosen({ value: idToText(existing.data.memberId), label: memberLabel(existing.data) })
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  const applyMember = useCallback(() => {
    if (!member.data) return
    const values = memberValues(member.data)
    setValue('firstName', values.firstName, { shouldDirty: true })
    setValue('middleName', values.middleName, { shouldDirty: true })
    setValue('lastName', values.lastName, { shouldDirty: true })
    setValue('gender', values.gender, { shouldDirty: true })
    setValue('dateOfBirth', values.dateOfBirth, { shouldDirty: true })
    setAppliedMemberId(member.data.id)
  }, [member.data, setValue])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/baptism') }
  //#endregion

  //#region Effects
  // A member chosen in the select fills the names, gender and date of birth once its data has arrived.
  useClearStaleValue(member.data !== undefined && member.data.id !== appliedMemberId, true, applyMember)
  //#endregion

  //#region Handlers
  const handleValid = async (values: BaptismFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toBaptismInput(values)) : await update.mutateAsync(toBaptismUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<BaptismFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/baptism" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const codeShown = isEdit || !options.data.isAutomaticCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formBaptism" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Person" description="Choose a member of the parish, or leave Member empty and type the details of a non-member.">
          <FormGrid cols={4} compact>
            <Show when={access.canWrite}>
              <FormSelect control={control} id="ddlMember" name="memberId" label="Member" placeholder="Select member" options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
            </Show>
            <Show when={codeShown}>
              <FormTextField control={control} id="txtBaptismCode" name="code" label="Baptism Code" required={codeRequired} disabled={isEdit} placeholder="Enter baptism code" maxLength={BAPTISM_FIELD_LIMITS.code} />
            </Show>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={BAPTISM_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={BAPTISM_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={BAPTISM_FIELD_LIMITS.name} />
            <FormSelect control={control} id="ddlGender" name="gender" label="Gender" required placeholder="Select gender" options={[...GENDER_OPTIONS]} />
            <FormTextField control={control} id="dtpDateOfBirth" name="dateOfBirth" label="Date Of Birth" type="date" placeholder="Select date of birth" max={today} />
            <FormTextField control={control} id="txtPlaceOfBirth" name="placeOfBirth" label="Place Of Birth" placeholder="Enter place of birth" maxLength={BAPTISM_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtFatherName" name="fatherName" label="Father Name" required placeholder="Enter father name" maxLength={BAPTISM_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMotherName" name="motherName" label="Mother Name" required placeholder="Enter mother name" maxLength={BAPTISM_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionBaptism" title="Baptism">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBaptismName" name="baptismName" label="Baptism Name" required placeholder="Enter baptism name" maxLength={BAPTISM_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpBaptismDate" name="baptismDate" label="Date Of Baptism" type="date" required placeholder="Select date of baptism" min={dateOfBirth || undefined} max={today} />
            <FormTextField control={control} id="txtPlace" name="place" label="Place Of Baptism" required placeholder="Enter place of baptism" maxLength={BAPTISM_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMinisterName" name="ministerName" label="Minister" required placeholder="Enter minister" maxLength={BAPTISM_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtGodfatherName" name="godfatherName" label="God Father Name" placeholder="Enter god father name" maxLength={BAPTISM_FIELD_LIMITS.personName} hint="A god father or a god mother is required." />
            <FormTextField control={control} id="txtGodmotherName" name="godmotherName" label="God Mother Name" placeholder="Enter god mother name" maxLength={BAPTISM_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRegister" title="Register">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBookNumber" name="bookNumber" label="Book Number" placeholder="Enter book number" maxLength={BAPTISM_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtBookPage" name="bookPage" label="Page Number" placeholder="Enter page number" maxLength={BAPTISM_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtEntryNumber" name="entryNumber" label="Entry Number" placeholder="Enter entry number" maxLength={BAPTISM_FIELD_LIMITS.book} />
          </FormGrid>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaNotations" name="notations" label="Notations" placeholder="Enter notations" rows={3} maxLength={BAPTISM_FIELD_LIMITS.notations} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={BAPTISM_FIELD_LIMITS.remarks} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveBaptism" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelBaptism" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
