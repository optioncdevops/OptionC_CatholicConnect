import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormRichTextEditor, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useCongregationAbsenceOptions, useCongregationMember, useCongregationMembers, useSaveCongregationAbsence } from '../hooks/useCongregationDetails'
import type { CongregationAbsence, CongregationAbsenceFormValues, CongregationAbsenceOptions } from '../types/Congregation.types'
import {
  congregationRecordRoute,
  emptyAbsence,
  isPortalManagedForm,
  memberName,
  recordFromState,
  recordReturnTarget,
  recordStateFromLocation,
  toAbsenceFields,
  toAbsenceFormValues,
  toLookupOptions,
  toMemberOptions,
  toMemberQuery,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_ASSIGNMENT_LIMITS, congregationAbsenceSchema } from '../validators/Congregation.validator'

interface AbsenceFormProps {
  kind: CongregationKindConfig
  target: CongregationRecordState
  /** The purposes, the countries and the diocese's country (the default Country of a new absence). */
  options: CongregationAbsenceOptions
  /** The member of Member Details; `undefined` on Congregation Details, where the form asks for the member. */
  member?: { id: number; firstName: string; lastName: string }
  /** The absence to edit, or `undefined` to add one. */
  absence?: CongregationAbsence
}

/**
 * Add Absence and Edit Absence (decision RC8, record only): the member (on Congregation Details), the purpose, the country (the diocese's by default), city, host institution,
 * address, contact phone and e-mail, Start Date, Expected Return Date, Return Date (a past absence can be recorded whole) and notes. Save and Cancel return to the Away & Abroad
 * tab of Congregation Details or of Member Details, where the form was opened.
 */
function AbsenceForm({ kind, target, options, member, absence }: AbsenceFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('absence'))
  const save = useSaveCongregationAbsence(kind, absence?.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const needsMember = member === undefined && absence === undefined
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationAbsenceFormValues>({
    mode: 'onChange',
    resolver: zodResolver(congregationAbsenceSchema(needsMember)),
    defaultValues: absence ? toAbsenceFormValues(absence) : emptyAbsence(options.dioceseCountryId),
  })
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const members = useCongregationMembers(kind, { ...toMemberQuery(target.presenceId, { ...INITIAL_TABLE_STATE, pageSize: 20, search: debouncedMember }, null), sortBy: 'name' })
  //#endregion

  //#region Functions
  const pageTitle = absence ? 'Edit Absence' : 'Add Absence'
  const goBack = () => {
    const back = recordReturnTarget(kind, 'absence', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationAbsenceFormValues) => {
    setFormError(undefined)
    const memberId = member?.id ?? absence?.memberId ?? toPositiveInt(values.memberId) ?? 0
    try {
      notify.result(pageTitle, await save.mutateAsync({ memberId, fields: toAbsenceFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationAbsenceFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id={`form${kind.label}Absence`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAbsence" title="Absence">
          <FormGrid cols={3}>
            {needsMember ? (
              <FormSelect id="ddlAbsenceMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
            ) : (
              <InputField id="txtAbsenceMember" label="Member" value={memberName(member ?? absence ?? { firstName: '', lastName: '' })} readOnly disabled />
            )}
            <FormSelect id="ddlAbsencePurpose" control={control} name="absencePurposeId" label="Purpose" required placeholder="Select purpose" options={toLookupOptions(options.purposes)} />
            <FormSelect id="ddlAbsenceCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toLookupOptions(options.countries)} />
            <FormTextField id="txtAbsenceCity" control={control} name="city" label="City" required autoFocus placeholder="Enter city" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.city} />
            <FormTextField id="txtAbsenceHostInstitution" control={control} name="hostInstitution" label="Host Institution" placeholder="Enter host institution" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.hostInstitution} />
            <FormTextField id="txtAbsenceAddress" control={control} name="addressAbroad" label="Address" placeholder="Enter address" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.address} />
            <FormTextField id="txtAbsenceContactPhone" control={control} name="contactPhone" label="Contact Phone" type="tel" placeholder="Enter contact phone" inputFormat="phone" />
            <FormTextField id="txtAbsenceContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionAbsenceDates" title="Dates And Notes">
          <FormGrid cols={3}>
            <FormTextField id="dtpAbsenceStartDate" control={control} name="startDate" label="Start Date" type="date" explainYearRange required placeholder="Select start date" />
            <FormTextField id="dtpAbsenceExpectedReturnDate" control={control} name="expectedReturnDate" label="Expected Return Date" type="date" explainYearRange placeholder="Select expected return date" />
            <FormTextField id="dtpAbsenceReturnDate" control={control} name="returnDate" label="Return Date" type="date" explainYearRange placeholder="Select return date" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaAbsenceNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.notes} minHeight={140} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Absence`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Absence`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** Reads the absence options (the default Country of a new absence) and the member of Member Details (its name) before the form is shown. */
function AbsenceFormLoader({ kind, target, absence }: { kind: CongregationKindConfig; target: CongregationRecordState; absence?: CongregationAbsence }) {
  const options = useCongregationAbsenceOptions(kind)
  const member = useCongregationMember(kind, target.memberId)
  const title = absence ? 'Edit Absence' : 'Add Absence'
  if (options.isLoading || (target.memberId !== undefined && member.isLoading)) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={title}>{errorMessage(options.error)}</Alert>
  if (target.memberId !== undefined && (member.error || !member.data)) return <Alert tone="danger" title={title}>{errorMessage(member.error)}</Alert>
  return <AbsenceForm kind={kind} target={target} options={options.data} member={member.data} absence={absence} />
}

/**
 * The page of `/add-religious-men-congregation-absence`, `/edit-religious-men-congregation-absence` and their Women routes: the type and the mode from the route; the presence id,
 * the member id (from Member Details) and, on an edit, the absence id with its row (there is no read-one call) from `location.state`.
 */
export default function CongregationAbsenceFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'absence')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target) return <Navigate to={route.kind.path} replace />
  const absence = route.mode === 'edit' ? recordFromState<CongregationAbsence>(target) : undefined
  if (route.mode === 'edit' && !absence) {
    const back = recordReturnTarget(route.kind, 'absence', target)
    return <Navigate to={back.path} state={back.state} replace />
  }
  const scoped = { presenceId: target.presenceId, memberId: target.memberId, id: absence?.id }
  return <AbsenceFormLoader key={`${route.kind.key}-${String(scoped.presenceId)}-${String(scoped.memberId ?? 0)}-${String(scoped.id ?? 0)}`} kind={route.kind} target={scoped} absence={absence} />
}
