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
import { useCreateEucharist, useEucharist, useEucharistMember, useEucharistMemberSearch, useEucharistOptions, useUpdateEucharist } from '../hooks/useEucharists'
import type { EucharistFormValues, EucharistMember } from '../types/Eucharist.types'
import { emptyEucharist, eucharistIdFromState, eucharistMemberLabel, eucharistMemberValues, toEucharistFormValues, toEucharistInput, toEucharistUpdateInput } from '../utils/eucharistUtils'
import { EUCHARIST_FIELD_LIMITS, EUCHARIST_MEMBER_PAGE_SIZE, eucharistSchema } from '../validators/Eucharist.validator'

const PAGE_TITLE = 'Holy Eucharist Details'

/**
 * Add (`/add-eucharist`) and edit (`/edit-eucharist`, the id in `location.state`) a holy eucharist entry of the signed-in user's parish. The person is a member
 * of the parish chosen in the Member select (searched on the server; choosing one fills the names and the parents of the member's baptism) or a non-member typed
 * in (decision P30). A member needs a baptism, an entry or a date on the member profile (P31): the form shows the rule as soon as the member is chosen, the API
 * enforces it. The Eucharist Id is typed only when the parish types its codes; otherwise the server gives it, and it never changes. The place and the minister
 * start as the parish name and the pastor. Cancel and a saved form return to the list.
 */
export default function EucharistFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/eucharist')
  const isEdit = location.pathname === '/edit-eucharist'
  const id = isEdit ? eucharistIdFromState(location.state) : undefined
  const existing = useEucharist(id)
  const options = useEucharistOptions()
  const create = useCreateEucharist()
  const update = useUpdateEucharist()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  /** The member whose data was last copied into the form (each member chosen; the stored member of an edit is not re-read). */
  const [appliedMember, setAppliedMember] = useState<EucharistMember>()
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Form
  const codeRequired = !isEdit && options.data?.isAutomaticCode === false
  const unbaptisedMemberId = appliedMember?.baptismDate === null ? idToText(appliedMember.id) : undefined
  const schema = useMemo(() => eucharistSchema(codeRequired, unbaptisedMemberId), [codeRequired, unbaptisedMemberId])
  const stored = useMemo(() => (isEdit ? (existing.data ? toEucharistFormValues(existing.data) : undefined) : (options.data ? emptyEucharist(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, getValues, formState: { isSubmitting, isDirty } } = useForm<EucharistFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyEucharist(),
    values: stored,
  })
  const [memberId, eucharistDate] = useWatch({ control, name: ['memberId', 'eucharistDate'] })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useEucharistMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: EUCHARIST_MEMBER_PAGE_SIZE }, access.canWrite)
  const chosenMemberId = toPositiveInt(memberId)
  const member = useEucharistMember(chosenMemberId !== undefined && chosenMemberId !== (appliedMember?.id ?? existing.data?.memberId ?? undefined) ? chosenMemberId : undefined)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && existing.data?.memberId && chosen === undefined) setChosen({ value: idToText(existing.data.memberId), label: eucharistMemberLabel(existing.data) })
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  const applyMember = useCallback(() => {
    if (!member.data) return
    const values = eucharistMemberValues(member.data, getValues())
    setValue('firstName', values.firstName, { shouldDirty: true })
    setValue('middleName', values.middleName, { shouldDirty: true })
    setValue('lastName', values.lastName, { shouldDirty: true })
    setValue('fatherName', values.fatherName, { shouldDirty: true })
    setValue('motherName', values.motherName, { shouldDirty: true })
    setAppliedMember(member.data)
  }, [member.data, setValue, getValues])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/eucharist') }
  //#endregion

  //#region Effects
  // A member chosen in the select fills the names and the parents once its data has arrived.
  useClearStaleValue(member.data !== undefined && member.data.id !== appliedMember?.id, true, applyMember)
  //#endregion

  //#region Handlers
  const handleValid = async (values: EucharistFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toEucharistInput(values)) : await update.mutateAsync(toEucharistUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<EucharistFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/eucharist" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const codeShown = isEdit || !options.data.isAutomaticCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formEucharist" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Person" description="Choose a baptised member of the parish, or leave Member empty and type the details of a non-member.">
          <FormGrid cols={4} compact>
            <Show when={access.canWrite}>
              <FormSelect control={control} id="ddlMember" name="memberId" label="Member" placeholder="Select member" options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
            </Show>
            <Show when={codeShown}>
              <FormTextField control={control} id="txtEucharistCode" name="code" label="Eucharist Code" required={codeRequired} disabled={isEdit} placeholder="Enter eucharist code" maxLength={EUCHARIST_FIELD_LIMITS.code} />
            </Show>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={EUCHARIST_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={EUCHARIST_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={EUCHARIST_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtFatherName" name="fatherName" label="Father Name" placeholder="Enter father name" maxLength={EUCHARIST_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMotherName" name="motherName" label="Mother Name" placeholder="Enter mother name" maxLength={EUCHARIST_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEucharist" title="Holy Eucharist">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="dtpEucharistDate" name="eucharistDate" label="Date Of Holy Eucharist" type="date" required placeholder="Select date of holy eucharist" max={today} />
            <FormTextField control={control} id="dtpReconciliationDate" name="reconciliationDate" label="Date Of Reconciliation" type="date" placeholder="Select date of reconciliation" max={eucharistDate || today} />
            <FormTextField control={control} id="txtPlace" name="place" label="Place Of Holy Eucharist" required placeholder="Enter place of holy eucharist" maxLength={EUCHARIST_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMinisterName" name="ministerName" label="Minister" required placeholder="Enter minister" maxLength={EUCHARIST_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRegister" title="Register">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBookNumber" name="bookNumber" label="Book Number" placeholder="Enter book number" maxLength={EUCHARIST_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtBookPage" name="bookPage" label="Page Number" placeholder="Enter page number" maxLength={EUCHARIST_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtEntryNumber" name="entryNumber" label="Entry Number" placeholder="Enter entry number" maxLength={EUCHARIST_FIELD_LIMITS.book} />
          </FormGrid>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaNotations" name="notations" label="Notations" placeholder="Enter notations" rows={3} maxLength={EUCHARIST_FIELD_LIMITS.notations} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={EUCHARIST_FIELD_LIMITS.remarks} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveEucharist" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelEucharist" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
