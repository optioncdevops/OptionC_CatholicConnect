import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormRichTextEditor, Select } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { FormFieldLabel } from '@app/components/formControls/FormFieldLabel'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveVicariate, useVicariate, useVicariateOptions } from '../hooks/useVicariates'
import type { VicariateFormValues } from '../types/Vicariate.types'
import { VICARIATE_PARISH_PATHS, VICARIATE_PATHS, emptyVicariate, toFormValues, toInput, toVicarOptions, vicariateIdFromState } from '../utils/vicariateUtils'
import { LANDLINE_COUNTRY_CODES, LANDLINE_DEFAULT_COUNTRY_CODE } from '../../diocese/validators/Diocese.validator'
import { VICARIATE_FIELD_LIMITS, vicariateSchema } from '../validators/Vicariate.validator'
import { VicariateParishGrid } from './partials/VicariateParishGrid'

const ADD_TITLE = 'Add Deanery'
const EDIT_TITLE = 'Edit Deanery'

/** Add (`/add-vicariate`) and edit (`/edit-vicariate`, the id in `location.state`) a vicariate (legacy `/add-vicariate-profile[/:id]`). */
export default function VicariateFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === VICARIATE_PATHS.edit
  const PAGE_TITLE = isEdit ? EDIT_TITLE : ADD_TITLE
  const id = isEdit ? vicariateIdFromState(location.state) : undefined
  const access = useFeatureAccess(VICARIATE_PATHS.list)
  const parishAccess = useFeatureAccess(VICARIATE_PARISH_PATHS.list)
  const existing = useVicariate(id)
  const options = useVicariateOptions()
  const save = useSaveVicariate(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  // The Id is typed (and required) on an add when the diocese types its ids; the server decides that, so the form follows the same answer.
  const codeRequired = !isEdit && !(options.data?.isAutoCode ?? false)
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<VicariateFormValues>({
    mode: 'onChange',
    resolver: zodResolver(vicariateSchema(codeRequired)),
    defaultValues: emptyVicariate(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const landlineCode = (useWatch({ control, name: 'landlineCountryCode' }) as string | undefined) ?? LANDLINE_DEFAULT_COUNTRY_CODE
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  /** The code list; a code saved with the record that the list does not offer is added, so the select never shows blank. */
  const landlineCodeOptions = LANDLINE_COUNTRY_CODES.some((item) => item.value === landlineCode) ? LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })) : [...LANDLINE_COUNTRY_CODES.map((item) => ({ value: item.value, label: item.label })), { value: landlineCode, label: landlineCode }]
  //#endregion

  //#region Handlers
  const handleValid = async (values: VicariateFormValues) => {
    setFormError(undefined)
    try {
      const saved = await save.mutateAsync(toInput(values, !isEdit))
      notify.result(PAGE_TITLE, saved)
      // A new deanery opens again on its edit screen, where the parishes can be added to it; an edit goes back to the list.
      if (!isEdit && saved.data) void navigate(VICARIATE_PATHS.edit, { state: { id: saved.data }, replace: true })
      else void navigate(VICARIATE_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<VicariateFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={VICARIATE_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const { vicars = [], isAutoCode = false } = options.data ?? {}
  const showCode = isEdit || !isAutoCode

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formVicariate" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information" description={isAutoCode && !isEdit ? 'The Id is generated when the deanery is saved.' : undefined}>
          <FormGrid>
            <Show when={showCode}>
              <FormTextField id="txtCode" control={control} name="code" label="Deanery Id" required={codeRequired} disabled={isEdit} autoFocus={showCode && !isEdit} placeholder="Enter Deanery Id" maxLength={VICARIATE_FIELD_LIMITS.code} />
            </Show>
            <FormTextField id="txtName" control={control} name="name" label="Deanery Name" required autoFocus={!(showCode && !isEdit)} placeholder="Enter Deanery Name" maxLength={VICARIATE_FIELD_LIMITS.name} />
            <FormSelect id="ddlVicarForane" control={control} name="vicarId" label="Vicar Forane" required placeholder="Select Vicar Forane" options={toVicarOptions(vicars)} />
            <FormTextField id="dtpStartDate" control={control} name="startedOn" label="Start Date" type="date" required placeholder="Select Start Date" max={today} />
            <FormTextField id="dtpEstablishmentDate" control={control} name="establishedOn" label="Establishment Date" type="date" required placeholder="Select Establishment Date" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={3}>
            <FormTextField id="txtMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" required placeholder="Enter Mobile Number" inputFormat="phone" />
            <div className="flex min-w-0 flex-col gap-1">
              <FormFieldLabel label="Phone (Landline)" htmlFor="ddlLandlineCountryCode" />
              <div className="grid min-w-0 grid-cols-[5.5rem_minmax(0,1fr)] items-start gap-2">
                <Select id="ddlLandlineCountryCode" label="Landline country code" hideLabel placeholder="Select Code" clearable={false} options={landlineCodeOptions} value={landlineCode} onChange={(value) => { setValue('landlineCountryCode', value ?? LANDLINE_DEFAULT_COUNTRY_CODE, { shouldDirty: true, shouldValidate: true }) }} />
                <FormTextField id="txtPhone" control={control} name="landline" label="Phone (Landline) Number" hideLabel type="tel" placeholder="Enter Phone (Landline)" inputFormat={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? 'phone' : 'digits'} maxLength={landlineCode === LANDLINE_DEFAULT_COUNTRY_CODE ? undefined : 14} />
              </div>
            </div>
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter Email" maxLength={VICARIATE_FIELD_LIMITS.email} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormSpan><FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter Notes" minHeight={140} maxLength={VICARIATE_FIELD_LIMITS.notes} /></FormSpan>
        </FormSection>

        <Show when={isEdit && id !== undefined && parishAccess.canRead}>
          <FormSection id="sectionParishDetails" title="Parish Details">
            <VicariateParishGrid vicariateId={id ?? 0} title={PAGE_TITLE} canWrite={access.canWrite} />
          </FormSection>
        </Show>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveVicariate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelVicariate" variant="outline" onClick={() => { void navigate(VICARIATE_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
