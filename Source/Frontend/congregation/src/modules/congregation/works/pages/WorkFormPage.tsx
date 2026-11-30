import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveWork, useWork, useWorkOptions, useWorkPresences } from '../hooks/useWorks'
import type { WorkDetail, WorkFormValues } from '../types/Work.types'
import { EMPTY_WORK, WORK_PATHS, toLookupOptions, toParishOptions, toPresenceOptions, toWorkFields, toWorkFormValues, workIdFromState } from '../utils/workUtils'
import { WORK_FIELD_LIMITS, workSchema } from '../validators/Work.validator'

interface WorkFormProps {
  existing?: WorkDetail
}

/** The form, once the edited work (if any) is read. */
function WorkForm({ existing }: WorkFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.works)
  const presences = useWorkPresences()
  const save = useSaveWork(existing?.id)
  //#endregion

  //#region States
  const isNew = existing === undefined
  const pageTitle = isNew ? 'Add Work' : 'Edit Work'
  const [formError, setFormError] = useState<string>()
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<WorkFormValues>({
    resolver: zodResolver(workSchema(isNew)),
    defaultValues: existing ? toWorkFormValues(existing) : EMPTY_WORK,
  })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Functions
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const options = useWorkOptions(toPositiveInt(presenceId), debouncedSearch)
  const parishOptions = toParishOptions(options.data?.parishes ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  const goToList = () => { void navigate(WORK_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: WorkFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ presenceId: toPositiveInt(values.presenceId) ?? 0, fields: toWorkFields(values, existing) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<WorkFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formWork" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionWork" title="Work">
          <FormGrid cols={3}>
            <Show when={isNew}>
              <FormSelect id="ddlWorkDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences.data ?? [])} loading={presences.isFetching} />
            </Show>
            <FormTextField id="txtWorkName" control={control} name="name" label="Work Name" required autoFocus placeholder="Enter work name" maxLength={WORK_FIELD_LIMITS.name} />
            <FormSelect id="ddlWorkType" control={control} name="workTypeId" label="Work Type" required placeholder="Select work type" searchable={false} options={toLookupOptions(options.data?.workTypes ?? [])} loading={options.isFetching} />
            <FormSelect id="ddlWorkParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={options.isFetching} disabled={presenceId === ''} />
            <FormTextField id="dtpWorkStartedOn" control={control} name="startedOn" label="Started On" type="date" placeholder="Select started on" max={todayIsoDate()} />
            <FormTextField id="dtpWorkEndedOn" control={control} name="endedOn" label="Ended On" type="date" placeholder="Select ended on" />
          </FormGrid>
          <FormCheckbox id="chkWorkActive" control={control} name="isActive" label="Active" />
        </FormSection>

        <FormSection id="sectionWorkContact" title="Address And Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtWorkAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={WORK_FIELD_LIMITS.address} />
            <FormTextField id="txtWorkAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={WORK_FIELD_LIMITS.address} />
            <FormTextField id="txtWorkCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={WORK_FIELD_LIMITS.city} />
            <FormTextField id="txtWorkZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={WORK_FIELD_LIMITS.zip} />
            <FormTextField id="txtWorkPhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={WORK_FIELD_LIMITS.phone} />
            <FormTextField id="txtWorkEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={WORK_FIELD_LIMITS.email} />
            <FormTextField id="txtWorkWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={WORK_FIELD_LIMITS.website} />
          </FormGrid>
          <FormTextarea id="txtaWorkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={WORK_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveWork" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelWork" variant="outline" onClick={goToList}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add Work (`/add-work`) and Edit Work (`/edit-work`, the work id in `location.state`), Provincial only like the list: the diocese (a new work only), name, type,
 * the parish it lies in (searched on the server), the dates, Active, address, contact, website and notes. An edit reads the work first. Cancel and a saved form
 * return to the list.
 */
export default function WorkFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === WORK_PATHS.edit
  const id = workIdFromState(state)
  const existing = useWork(isEdit ? id : undefined)
  if (isEdit && id === undefined) return <Navigate to={WORK_PATHS.list} replace />
  if (!isEdit) return <WorkForm />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Work">{errorMessage(existing.error)}</Alert>
  return <WorkForm key={existing.data.id} existing={existing.data} />
}
