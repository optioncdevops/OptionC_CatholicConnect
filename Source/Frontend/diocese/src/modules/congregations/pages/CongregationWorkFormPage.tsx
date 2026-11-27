import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import {
  useCongregationAssignmentOptions,
  useCongregationParishOptions,
  useCongregationWork,
  useCongregationWorkOptions,
  useSaveCongregationWork,
} from '../hooks/useCongregationDetails'
import type { CongregationWorkDetail, CongregationWorkFormValues } from '../types/Congregation.types'
import {
  ASSIGNMENT_KIND_INSTITUTION,
  EMPTY_WORK,
  congregationRecordRoute,
  isPortalManagedForm,
  recordReturnTarget,
  recordStateFromLocation,
  toLookupOptions,
  toParishOptions,
  toTargetOptions,
  toWorkFields,
  toWorkFormValues,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_WORK_LIMITS, congregationWorkSchema } from '../validators/Congregation.validator'

interface WorkFormProps {
  kind: CongregationKindConfig
  target: CongregationRecordState
  existing?: CongregationWorkDetail
}

/**
 * Add Work and Edit Work (RC5): name, type, the parish it is located in and the parish institution it is (both searched on the server among those of the diocese; the API sets the
 * parish of a work given only its institution), the dates, address, contact, website, notes and Active. Save and Cancel return to the Works tab of Congregation Details.
 */
function WorkForm({ kind, target, existing }: WorkFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('work'))
  const save = useSaveCongregationWork(kind, target.presenceId, target.id)
  const options = useCongregationWorkOptions(kind)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [parishSearch, setParishSearch] = useState('')
  const [institutionSearch, setInstitutionSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationWorkFormValues>({ resolver: zodResolver(congregationWorkSchema), defaultValues: existing ? toWorkFormValues(existing) : EMPTY_WORK })
  const debouncedParish = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const debouncedInstitution = useDebounce(institutionSearch, appConfig.searchDebounceMs)
  const parishes = useCongregationParishOptions(kind, undefined, debouncedParish)
  const institutions = useCongregationAssignmentOptions(kind, target.presenceId, toPositiveInt(ASSIGNMENT_KIND_INSTITUTION) ?? 0, debouncedInstitution)
  //#endregion

  //#region Functions
  const pageTitle = target.id === undefined ? 'Add Work' : 'Edit Work'
  const today = todayIsoDate()
  const workTypeOptions = toLookupOptions(options.data?.workTypes ?? [])
  const parishOptions = toParishOptions(parishes.data ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  const institutionOptions = toTargetOptions(institutions.data?.targets ?? [])
  if (existing?.parishInstitutionId && existing.parishInstitutionName && !institutionOptions.some((option) => option.value === String(existing.parishInstitutionId))) {
    institutionOptions.unshift({ value: String(existing.parishInstitutionId), label: existing.parishInstitutionName })
  }
  const goBack = () => {
    const back = recordReturnTarget(kind, 'work', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationWorkFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toWorkFields(values, existing)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationWorkFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id={`form${kind.label}Work`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionWork" title="Work">
          <FormGrid cols={3}>
            <FormTextField id="txtWorkName" control={control} name="name" label="Work Name" required autoFocus placeholder="Enter work name" maxLength={CONGREGATION_WORK_LIMITS.name} />
            <FormSelect id="ddlWorkType" control={control} name="workTypeId" label="Work Type" required placeholder="Select work type" searchable={false} options={workTypeOptions} loading={options.isFetching} />
            <FormSelect id="ddlWorkParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={parishes.isFetching} />
            <FormSelect
              id="ddlWorkParishInstitution"
              control={control}
              name="parishInstitutionId"
              label="Parish Institution"
              placeholder="Select parish institution"
              clearable
              options={institutionOptions}
              onSearch={setInstitutionSearch}
              loading={institutions.isFetching}
            />
            <FormTextField id="dtpWorkStartedOn" control={control} name="startedOn" label="Started On" type="date" placeholder="Select started on" max={today} />
            <FormTextField id="dtpWorkEndedOn" control={control} name="endedOn" label="Ended On" type="date" placeholder="Select ended on" />
          </FormGrid>
          <FormCheckbox id="chkWorkActive" control={control} name="isActive" label="Active" />
        </FormSection>

        <FormSection id="sectionWorkAddress" title="Address And Contact">
          <FormGrid cols={3}>
            <FormTextField id="txtWorkAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={CONGREGATION_WORK_LIMITS.address} />
            <FormTextField id="txtWorkAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={CONGREGATION_WORK_LIMITS.address} />
            <FormTextField id="txtWorkCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={CONGREGATION_WORK_LIMITS.city} />
            <FormTextField id="txtWorkZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={CONGREGATION_WORK_LIMITS.zip} />
            <FormTextField id="txtWorkPhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={CONGREGATION_WORK_LIMITS.phone} />
            <FormTextField id="txtWorkEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={CONGREGATION_WORK_LIMITS.email} />
            <FormTextField id="txtWorkWebsite" control={control} name="website" label="Website" placeholder="Enter website" maxLength={CONGREGATION_WORK_LIMITS.website} />
          </FormGrid>
          <FormTextarea id="txtaWorkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_WORK_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Work`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Work`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** Reads the edited work (if any) before the form is shown. */
function WorkFormLoader({ kind, target }: { kind: CongregationKindConfig; target: CongregationRecordState }) {
  const existing = useCongregationWork(kind, target.id)
  if (target.id === undefined) return <WorkForm kind={kind} target={target} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Work">{errorMessage(existing.error)}</Alert>
  return <WorkForm kind={kind} target={target} existing={existing.data} />
}

/**
 * The page of `/add-religious-men-congregation-work`, `/edit-religious-men-congregation-work` and their Women routes: the type and the mode from the route, the presence id (and
 * the work id of an edit) from `location.state`.
 */
export default function CongregationWorkFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'work')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target || (route.mode === 'edit' && target.id === undefined)) return <Navigate to={route.kind.path} replace />
  const scoped = route.mode === 'edit' ? target : { ...target, id: undefined, record: undefined }
  return <WorkFormLoader key={`${route.kind.key}-${String(scoped.presenceId)}-${String(scoped.id ?? 0)}`} kind={route.kind} target={scoped} />
}
