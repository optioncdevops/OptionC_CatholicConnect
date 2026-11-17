import { useCallback, useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateInstitution, useInstitution, useInstitutionOptions, useUpdateInstitution } from '../hooks/useInstitutions'
import type { InstitutionFormValues } from '../types/Institution.types'
import { emptyInstitution, institutionIdFromState, toInstitutionFormValues, toInstitutionInput, toInstitutionUpdateInput } from '../utils/institutionUtils'
import { INSTITUTION_FIELD_LIMITS, institutionSchema } from '../validators/Institution.validator'
import { MembersCard } from './partials/MembersCard'

const PAGE_TITLE = 'Institution Details'

/**
 * Add (`/add-institution`) and edit (`/edit-institution`, the id in `location.state`) an institution of the signed-in user's parish (legacy "Institution
 * Details"): Basic Information, Contact Details and the additional notes, saved as one JSON body; on an edit the Members card holds the office bearers, each
 * saved on its own. A new form starts with the parish's country and state. The legacy Institute Name select waits for the institutes (decision P23). Cancel
 * and a saved form return to the list.
 */
export default function InstitutionFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/institutions')
  const isEdit = location.pathname === '/edit-institution'
  const id = isEdit ? institutionIdFromState(location.state) : undefined
  const existing = useInstitution(id)
  const options = useInstitutionOptions()
  const create = useCreateInstitution()
  const update = useUpdateInstitution()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const countries = options.data?.countries
  const stateRequired = useCallback((countryId: string) => countries?.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [countries])
  const schema = useMemo(() => institutionSchema(stateRequired), [stateRequired])
  const stored = useMemo(() => (isEdit ? (existing.data ? toInstitutionFormValues(existing.data) : undefined) : (options.data ? emptyInstitution(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<InstitutionFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyInstitution(),
    values: stored,
  })
  const [countryId, stateId] = useWatch({ control, name: ['countryId', 'stateId'] })
  const hasStates = stateRequired(countryId)
  const allStates = options.data?.states
  const countryStates = useMemo(() => (allStates ?? []).filter((item) => idToText(item.countryId) === countryId), [allStates, countryId])
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/institutions') }
  const clearState = useCallback(() => { setValue('stateId', '', { shouldDirty: true }) }, [setValue])
  //#endregion

  //#region Effects
  // A chosen state is cleared when the chosen country has no states or does not hold it; nothing is judged before the lists are loaded.
  const stateIsStale = allStates !== undefined && (!hasStates || !countryStates.some((item) => idToText(item.stateId) === stateId))
  useClearStaleValue(stateIsStale, stateId !== '', clearState)
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstitutionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toInstitutionInput(values)) : await update.mutateAsync(toInstitutionUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InstitutionFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/institutions" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formInstitution" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id="txtInstitutionCode" name="code" label="Institution Id" required autoFocus placeholder="Enter institution id" maxLength={INSTITUTION_FIELD_LIMITS.code} />
            <FormTextField control={control} id="txtInstitutionName" name="name" label="Institution Name" required placeholder="Enter institution name" maxLength={INSTITUTION_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtMotto" name="motto" label="Motto" placeholder="Enter motto" maxLength={INSTITUTION_FIELD_LIMITS.motto} />
            <FormTextField control={control} id="dtpStartDate" name="startedOn" label="Start Date" type="date" required placeholder="Select start date" max={today} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
            <FormSwitch control={control} id="chkManagedByParish" name="isManagedByParish" label="Is Managed By Parish" description="Off when a religious institute runs the institution." />
            <FormSpan>
              <FormTextarea control={control} id="txtaVision" name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={INSTITUTION_FIELD_LIMITS.statement} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaMission" name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={INSTITUTION_FIELD_LIMITS.statement} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid>
            <FormTextField control={control} id="txtAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={INSTITUTION_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={INSTITUTION_FIELD_LIMITS.address} />
            <FormTextField control={control} id="txtCity" name="city" label="City" required placeholder="Enter city" maxLength={INSTITUTION_FIELD_LIMITS.city} />
            <FormSelect control={control} id="ddlCountry" name="countryId" label="Country" required clearable={false} placeholder="Select country" options={(countries ?? []).map((country) => ({ value: idToText(country.countryId), label: country.countryName }))} />
            <Show when={hasStates}>
              <FormSelect control={control} id="ddlState" name="stateId" label="State" required clearable={false} placeholder="Select state" options={countryStates.map((item) => ({ value: idToText(item.stateId), label: item.stateName }))} />
            </Show>
            <FormTextField control={control} id="txtZipCode" name="zipCode" label="Zip Code" required placeholder="Enter zip code" maxLength={INSTITUTION_FIELD_LIMITS.zip} />
            <FormTextField control={control} id="txtMobileNumber" name="mobile" label="Mobile Number" type="tel" required placeholder="Enter mobile number" maxLength={INSTITUTION_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtLandline" name="landline" label="Phone (Landline)" type="tel" placeholder="Enter phone (landline)" maxLength={INSTITUTION_FIELD_LIMITS.phone} />
            <FormTextField control={control} id="txtInstitutionEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={INSTITUTION_FIELD_LIMITS.email} autoComplete="off" />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={INSTITUTION_FIELD_LIMITS.website} />
            <FormSpan>
              <FormTextarea control={control} id="txtaNotes" name="notes" label="Additional Notes" placeholder="Enter additional notes" rows={3} maxLength={INSTITUTION_FIELD_LIMITS.notes} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions variant="inline">
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveInstitution" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelInstitution" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={isEdit && id !== undefined && existing.data}>
        <FormSection id="sectionMembers" title="Institution Members">
          <MembersCard institutionId={id ?? 0} establishedOn={isoDatePart(existing.data?.establishedOn)} options={options.data} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
