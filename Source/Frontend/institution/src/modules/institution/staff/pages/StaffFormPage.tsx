import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCreateStaff, useStaffJobRoles, useStaffPeople, useStaffRow, useUpdateStaff } from '../hooks/useStaff'
import type { StaffFormValues, StaffRecord } from '../types/Staff.types'
import { PERSON_SOURCE_OPTIONS, STAFF_PATHS, emptyStaff, staffStateFromLocation, toJobRoleOptions, toStaffFormValues, toStaffInput, toStaffUpdateInput } from '../utils/staffUtils'
import { ENTERED_PERSON_SOURCE, STAFF_FIELD_LIMITS, staffSchema } from '../validators/Staff.validator'

interface StaffFormProps {
  /** The row to edit; undefined for an add. */
  row?: StaffRecord
}

const PICKER_PAGE_SIZE = 20

/**
 * Add Staff / Edit Staff (IN10, IN32): who the person is (entered by the institution, or a parish member, pastor or religious picked from the institution's diocese with a
 * server-side search), the job role (active roles of the institution), Date From and notes; an entered person also has e-mail, phone and address. An edit with another
 * job role ends the current row the day before the new Date From and starts a new one, so the history is kept (IN29). A picked person's names come from the record.
 */
function StaffForm({ row }: StaffFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.staff)
  const jobRoles = useStaffJobRoles()
  const create = useCreateStaff()
  const update = useUpdateStaff()
  //#endregion

  //#region States
  const pageTitle = row ? 'Edit Staff' : 'Add Staff'
  const [formError, setFormError] = useState<string>()
  const [personSearch, setPersonSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<StaffFormValues>({ resolver: zodResolver(staffSchema(!row)), defaultValues: row ? toStaffFormValues(row) : emptyStaff() })
  const personSource = useWatch({ control, name: 'personSource' })
  const entered = row ? row.personSource === 1 : personSource === ENTERED_PERSON_SOURCE
  const debouncedSearch = useDebounce(personSearch.trim(), appConfig.searchDebounceMs)
  const people = useStaffPeople({ personSource: toPositiveInt(personSource) ?? 0, search: debouncedSearch, pageNumber: 1, pageSize: PICKER_PAGE_SIZE }, STAFF_FIELD_LIMITS.personSearchMin)
  const jobRoleOptions = useMemo(() => toJobRoleOptions(jobRoles.data ?? []), [jobRoles.data])
  const personOptions = useMemo(() => (people.data?.items ?? []).map((person) => ({ value: String(person.id), label: person.name, description: [person.parishName, person.kind].filter(Boolean).join(' - ') })), [people.data])
  //#endregion

  //#region Functions
  const goBack = () => { void navigate(STAFF_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: StaffFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, row ? await update.mutateAsync(toStaffUpdateInput(values, row)) : await create.mutateAsync(toStaffInput(values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<StaffFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formStaff" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Person">
          <Show when={!row}>
            <FormRadioGroup id="rdoPersonSource" control={control} name="personSource" legend="Who Is The Person" options={PERSON_SOURCE_OPTIONS} inline required />
          </Show>
          <Show when={!row && !entered}>
            <FormGrid cols={3}>
              <FormSelect id="ddlStaffPerson" control={control} name="personId" label="Person" required placeholder="Select person" options={personOptions} onSearch={setPersonSearch} loading={people.isFetching} hint="Type at least three letters of the start of the last name, first name or e-mail; the adults of the institution's diocese are searched." />
            </FormGrid>
          </Show>
          <Show when={entered || row}>
            <FormGrid cols={3}>
              <FormTextField id="txtStaffFirstName" control={control} name="firstName" label="First Name" required autoFocus={!row || entered} placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} disabled={!entered} />
              <FormTextField id="txtStaffLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} disabled={!entered} />
              <FormTextField id="txtStaffEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} disabled={!entered} hint="Needed when the person may sign in." />
              <FormTextField id="txtStaffPhone" control={control} name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" maxLength={STAFF_FIELD_LIMITS.phone} disabled={!entered} />
            </FormGrid>
          </Show>
          <Show when={entered}>
            <FormAddressLines control={control} id="txtStaffAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={STAFF_FIELD_LIMITS.addressLine} />
            <FormGrid cols={3}>
              <FormTextField id="txtStaffCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={STAFF_FIELD_LIMITS.city} />
              <FormTextField id="txtStaffZipCode" control={control} name="zipCode" label="Zip Code" inputFormat="zip" placeholder="Enter zip code" maxLength={STAFF_FIELD_LIMITS.zipCode} />
            </FormGrid>
          </Show>
        </FormSection>
        <FormSection id="sectionRole" title="Role">
          <FormGrid cols={3}>
            <FormSelect id="ddlStaffJobRole" control={control} name="jobRoleId" label="Job Role" required placeholder="Select job role" options={jobRoleOptions} loading={jobRoles.isFetching} hint={row ? 'Another job role ends this row the day before Date From and starts a new one.' : undefined} />
            <FormTextField id="dtpStaffDateFrom" control={control} name="dateFrom" label="Date From" type="date" required placeholder="Select date from" />
            <FormSpan>
              <FormTextarea id="txtaStaffNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={STAFF_FIELD_LIMITS.notes} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveStaff" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelStaff" variant="outline" startIcon={<Icon as={X} />} onClick={goBack} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** `/add-staff` (no state) and `/edit-staff` (the id in `location.state`); an edit reads the row from the API first. */
export default function StaffFormPage() {
  //#region Hooks
  const location = useLocation()
  const target = location.pathname === STAFF_PATHS.edit ? staffStateFromLocation(location.state) : undefined
  const existing = useStaffRow(target?.id)
  //#endregion

  //#region Render
  if (location.pathname === STAFF_PATHS.edit && !target) return <Alert tone="danger" title="Edit Staff">Open a staff person from the Staff list.</Alert>
  if (target && existing.isLoading) return <PageSpinner />
  if (target && (existing.error || !existing.data)) return <Alert tone="danger" title="Edit Staff">{errorMessage(existing.error)}</Alert>
  return <StaffForm key={String(target?.id ?? 0)} row={existing.data?.staff} />
  //#endregion
}
