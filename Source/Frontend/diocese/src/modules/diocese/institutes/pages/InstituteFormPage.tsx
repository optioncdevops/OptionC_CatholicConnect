import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useInstitute, useSaveInstitute } from '../hooks/useInstitutes'
import type { InstituteFormValues } from '../types/Institute.types'
import { INSTITUTE_MANAGE_BY_OPTIONS, INSTITUTE_PATHS, INSTITUTE_STATUS_OPTIONS, emptyInstitute, instituteIdFromState, toFormValues, toInput } from '../utils/instituteUtils'
import { INSTITUTE_FIELD_LIMITS, instituteSchema } from '../validators/Institute.validator'

const ADD_TITLE = 'Add Institute'
const EDIT_TITLE = 'Edit Institute'

/** Add (`/add-institute`) and edit (`/edit-institute`, the id in `location.state`) an institute (legacy modal "Add Institute" / "Edit Institute" of `/institute`). */
export default function InstituteFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === INSTITUTE_PATHS.edit
  const PAGE_TITLE = isEdit ? EDIT_TITLE : ADD_TITLE
  const id = isEdit ? instituteIdFromState(location.state) : undefined
  const access = useFeatureAccess(INSTITUTE_PATHS.list)
  const existing = useInstitute(id)
  const save = useSaveInstitute(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<InstituteFormValues>({
    mode: 'onChange',
    resolver: zodResolver(instituteSchema),
    defaultValues: emptyInstitute(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstituteFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values)))
      void navigate(INSTITUTE_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InstituteFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={INSTITUTE_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formInstitute" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionInstituteInformation" title="Institute Information">
          <FormGrid cols={4}>
            <FormTextField id="txtInstituteId" control={control} name="code" label="Institute Id" required autoFocus placeholder="Enter institute id" maxLength={INSTITUTE_FIELD_LIMITS.code} />
            <FormTextField id="txtInstituteName" control={control} name="name" label="Institute Name" required placeholder="Enter institute name" maxLength={INSTITUTE_FIELD_LIMITS.name} />
            <FormSelect id="ddlManageBy" control={control} name="manageBy" label="Manage By" required placeholder="Select manage by" options={[...INSTITUTE_MANAGE_BY_OPTIONS]} />
            <FormSelect id="ddlStatus" control={control} name="isActive" label="Status" required placeholder="Select status" options={[...INSTITUTE_STATUS_OPTIONS]} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveInstitute" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelInstitute" variant="outline" onClick={() => { void navigate(INSTITUTE_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
