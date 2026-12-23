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
import { useAnointing, useAnointingMember, useAnointingMemberSearch, useAnointingOptions, useCreateAnointing, useUpdateAnointing } from '../hooks/useAnointings'
import type { AnointingFormValues, AnointingMember } from '../types/Anointing.types'
import { anointingIdFromState, anointingMemberLabel, anointingMemberValues, emptyAnointing, toAnointingFormValues, toAnointingInput, toAnointingUpdateInput } from '../utils/anointingUtils'
import { ANOINTING_FIELD_LIMITS, ANOINTING_MEMBER_PAGE_SIZE, anointingSchema } from '../validators/Anointing.validator'

const PAGE_TITLE = 'Anointing Of The Sick Details'

/**
 * Add (`/add-anointing`) and edit (`/edit-anointing`, the id in `location.state`) an anointing of the sick entry of the signed-in user's parish. The person is a
 * member of the parish chosen in the Member select (searched on the server; choosing one fills the names) or a non-member typed in (decision P30); a member may
 * be anointed several times, once per date (the API enforces it). The Parish Or Hospital field is saved (the legacy form dropped it). The Anointing Id is typed
 * only when the parish types its codes; otherwise the server gives it, and it never changes. The place and the minister start as the parish name and the
 * pastor. Cancel and a saved form return to the list.
 */
export default function AnointingFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/anointing-sick')
  const isEdit = location.pathname === '/edit-anointing'
  const id = isEdit ? anointingIdFromState(location.state) : undefined
  const existing = useAnointing(id)
  const options = useAnointingOptions()
  const create = useCreateAnointing()
  const update = useUpdateAnointing()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [searchText, setSearchText] = useState('')
  /** The member whose data was last copied into the form (each member chosen; the stored member of an edit is not re-read). */
  const [appliedMember, setAppliedMember] = useState<AnointingMember>()
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Form
  const codeRequired = !isEdit && options.data?.isAutomaticCode === false
  const schema = useMemo(() => anointingSchema(codeRequired), [codeRequired])
  const stored = useMemo(() => (isEdit ? (existing.data ? toAnointingFormValues(existing.data) : undefined) : (options.data ? emptyAnointing(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<AnointingFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyAnointing(),
    values: stored,
  })
  const memberId = useWatch({ control, name: 'memberId' })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useAnointingMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: ANOINTING_MEMBER_PAGE_SIZE }, access.canWrite)
  const chosenMemberId = toPositiveInt(memberId)
  const member = useAnointingMember(chosenMemberId !== undefined && chosenMemberId !== (appliedMember?.id ?? existing.data?.memberId ?? undefined) ? chosenMemberId : undefined)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && existing.data?.memberId && chosen === undefined) setChosen({ value: idToText(existing.data.memberId), label: anointingMemberLabel(existing.data) })
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  const applyMember = useCallback(() => {
    if (!member.data) return
    const values = anointingMemberValues(member.data)
    setValue('firstName', values.firstName, { shouldDirty: true })
    setValue('middleName', values.middleName, { shouldDirty: true })
    setValue('lastName', values.lastName, { shouldDirty: true })
    setAppliedMember(member.data)
  }, [member.data, setValue])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/anointing-sick') }
  //#endregion

  //#region Effects
  // A member chosen in the select fills the names once its data has arrived.
  useClearStaleValue(member.data !== undefined && member.data.id !== appliedMember?.id, true, applyMember)
  //#endregion

  //#region Handlers
  const handleValid = async (values: AnointingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toAnointingInput(values)) : await update.mutateAsync(toAnointingUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AnointingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/anointing-sick" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const codeShown = isEdit || !options.data.isAutomaticCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formAnointing" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Person" description="Choose a member of the parish, or leave Member empty and type the details of a non-member.">
          <FormGrid cols={4} compact>
            <Show when={access.canWrite}>
              <FormSelect control={control} id="ddlMember" name="memberId" label="Member" placeholder="Select member" options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
            </Show>
            <Show when={codeShown}>
              <FormTextField control={control} id="txtAnointingCode" name="code" label="Anointing Code" required={codeRequired} disabled={isEdit} placeholder="Enter anointing code" maxLength={ANOINTING_FIELD_LIMITS.code} />
            </Show>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={ANOINTING_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMiddleName" name="middleName" label="Middle Name" placeholder="Enter middle name" maxLength={ANOINTING_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={ANOINTING_FIELD_LIMITS.name} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAnointing" title="Anointing Of The Sick">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="dtpAnointingDate" name="anointingDate" label="Date Of Anointing" type="date" required placeholder="Select date of anointing" max={today} />
            <FormTextField control={control} id="txtLocation" name="location" label="Parish Or Hospital" placeholder="Enter parish or hospital" maxLength={ANOINTING_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtPlace" name="place" label="Name Of The Place" required placeholder="Enter name of the place" maxLength={ANOINTING_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMinisterName" name="ministerName" label="Minister" required placeholder="Enter minister" maxLength={ANOINTING_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="dtpMassDate" name="massDate" label="Mass Conducted On" type="date" placeholder="Select mass conducted on" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRegister" title="Register">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBookNumber" name="bookNumber" label="Book Number" placeholder="Enter book number" maxLength={ANOINTING_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtBookPage" name="bookPage" label="Page Number" placeholder="Enter page number" maxLength={ANOINTING_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtEntryNumber" name="entryNumber" label="Entry Number" placeholder="Enter entry number" maxLength={ANOINTING_FIELD_LIMITS.book} />
          </FormGrid>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaNotations" name="notations" label="Notations" placeholder="Enter notations" rows={3} maxLength={ANOINTING_FIELD_LIMITS.notations} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={ANOINTING_FIELD_LIMITS.remarks} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveAnointing" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelAnointing" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
