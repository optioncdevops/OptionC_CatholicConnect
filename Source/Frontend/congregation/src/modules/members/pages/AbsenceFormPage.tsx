import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAbsenceOptions, useMember, useMemberAbsence, useMembers, useSaveAbsence } from '../hooks/useMembers'
import type { Absence, AbsenceFormValues, MemberRecordState, MemberRef } from '../types/Member.types'
import {
  MEMBER_PATHS,
  emptyAbsence,
  memberName,
  memberRecordFromState,
  memberRecordReturn,
  toAbsenceFields,
  toAbsenceFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  toMemberRef,
} from '../utils/memberUtils'
import { ASSIGNMENT_FIELD_LIMITS, absenceSchema } from '../validators/Member.validator'

/** The number of members one search of the Member select returns. */
const MEMBER_SEARCH_PAGE_SIZE = 20

interface AbsenceFormProps {
  /** The member of the absence (opened from Member Details); `undefined` on a new absence from the Away & Abroad page, where the form asks for the member. */
  member?: MemberRef
  /** The absence to edit, or `undefined` to add one. */
  absence?: Absence
  /** What the page received: where Save and Cancel return to. */
  record: MemberRecordState
}

/** The form, once the member and the edited absence (if any) are read. */
function AbsenceForm({ member, absence, record }: AbsenceFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const pageTitle = absence ? 'Edit Absence' : 'Add Absence'
  const [formError, setFormError] = useState<string>()
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveAbsence(absence?.id)
  const options = useAbsenceOptions(member?.presenceId ?? absence?.presenceId)
  const members = useMembers({ ...toMemberQuery({ ...INITIAL_TABLE_STATE, pageSize: MEMBER_SEARCH_PAGE_SIZE, search: debouncedMember }, null, null, null), sortBy: 'name' })
  const needsMember = member === undefined && absence === undefined
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<AbsenceFormValues>({
    resolver: zodResolver(absenceSchema(needsMember)),
    defaultValues: absence ? toAbsenceFormValues(absence) : emptyAbsence(options.data?.dioceseCountryId),
  })
  const countryId = useWatch({ control, name: 'countryId' })
  //#endregion

  //#region Functions
  const goBack = () => {
    const back = memberRecordReturn(record, MEMBER_PATHS.absences)
    void navigate(back.path, back.state ? { state: back.state } : undefined)
  }
  //#endregion

  //#region Effects
  // A new absence takes the diocese's country once the options have loaded (the form may have opened before them).
  const defaultCountry = options.data?.dioceseCountryId
  useEffect(() => {
    if (!absence && countryId === '' && defaultCountry) setValue('countryId', String(defaultCountry))
  }, [absence, countryId, defaultCountry, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: AbsenceFormValues) => {
    setFormError(undefined)
    const target = member?.id ?? absence?.memberId ?? toPositiveInt(values.memberId) ?? 0
    try {
      notify.result(pageTitle, await save.mutateAsync({ memberId: target, fields: toAbsenceFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AbsenceFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formAbsence" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAbsence" title="Absence">
          <FormGrid cols={3}>
            {needsMember ? (
              <FormSelect id="ddlAbsenceMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
            ) : (
              <InputField id="txtAbsenceMember" label="Member" value={memberName(member ?? absence ?? { firstName: '', lastName: '' })} readOnly disabled />
            )}
            <FormSelect id="ddlAbsencePurpose" control={control} name="absencePurposeId" label="Purpose" required placeholder="Select purpose" searchable={false} options={toLookupOptions(options.data?.purposes ?? [])} loading={options.isFetching} />
            <FormTextField id="dtpAbsenceStartDate" control={control} name="startDate" label="Start Date" type="date" required autoFocus placeholder="Select start date" />
            <FormTextField id="dtpAbsenceExpectedReturnDate" control={control} name="expectedReturnDate" label="Expected Return Date" type="date" placeholder="Select expected return date" />
            <FormTextField id="dtpAbsenceReturnDate" control={control} name="returnDate" label="Return Date" type="date" placeholder="Select return date" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAbsencePlace" title="Place And Contact">
          <FormGrid cols={3}>
            <FormSelect id="ddlAbsenceCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toLookupOptions(options.data?.countries ?? [])} loading={options.isFetching} />
            <FormTextField id="txtAbsenceCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={ASSIGNMENT_FIELD_LIMITS.city} />
            <FormTextField id="txtAbsenceHostInstitution" control={control} name="hostInstitution" label="Host Institution" placeholder="Enter host institution" maxLength={ASSIGNMENT_FIELD_LIMITS.hostInstitution} />
            <FormTextField id="txtAbsenceAddress" control={control} name="addressAbroad" label="Address" placeholder="Enter address" maxLength={ASSIGNMENT_FIELD_LIMITS.address} />
            <FormTextField id="txtAbsenceContactPhone" control={control} name="contactPhone" label="Contact Phone" placeholder="Enter contact phone" maxLength={ASSIGNMENT_FIELD_LIMITS.phone} />
            <FormTextField id="txtAbsenceContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={ASSIGNMENT_FIELD_LIMITS.email} />
          </FormGrid>
          <FormTextarea id="txtaAbsenceNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={ASSIGNMENT_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveAbsence" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAbsence" variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add Absence (`/add-absence`) and Edit Absence (`/edit-absence`), record only, for the roles with the Away & Abroad right (Provincial and Local Superior: the own
 * house's residents; the API decides): `location.state` carries `{ memberId, id, tab }` (`MemberRecordState`). The form holds the member (asked for on a new
 * absence from the Away & Abroad page), the purpose, Start Date, Expected Return Date, Return Date (a past absence can be recorded whole), the country (the
 * diocese's by default), city, host institution, address, contact phone and e-mail, and notes. Save and Cancel return to Away & Abroad, or to the Away & Abroad
 * tab of Member Details.
 */
export default function AbsenceFormPage() {
  const { pathname, state } = useLocation()
  const access = useFeatureAccess(PORTAL_PATHS.absences)
  const isEdit = pathname === MEMBER_PATHS.editAbsence
  const record = memberRecordFromState(state)
  const member = useMember(isEdit ? undefined : record.memberId)
  const existing = useMemberAbsence(isEdit ? record.memberId : undefined, isEdit ? record.id : undefined)
  const back = memberRecordReturn(record, MEMBER_PATHS.absences)
  const leave = <Navigate to={back.path} state={back.state} replace />
  if (!access.canWrite) return leave
  if (isEdit) {
    if (record.memberId === undefined || record.id === undefined) return leave
    if (existing.isLoading) return <PageSpinner />
    if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Absence">{errorMessage(existing.error)}</Alert>
    return <AbsenceForm key={existing.data.id} absence={existing.data} record={record} />
  }
  if (record.memberId === undefined) return <AbsenceForm record={record} />
  if (member.isLoading) return <PageSpinner />
  if (member.error || !member.data) return <Alert tone="danger" title="Add Absence">{errorMessage(member.error)}</Alert>
  return <AbsenceForm key={member.data.id} member={toMemberRef(member.data)} record={record} />
}
