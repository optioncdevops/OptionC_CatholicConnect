import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormMultiSelect, FormRequiredNote, FormSection, FormTextField } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSchoolGroup, useSchoolGroupDetails } from '../hooks/useSchoolGroups'
import type { SchoolGroupFormValues } from '../types/SchoolGroup.types'
import { SCHOOL_GROUP_PATHS, SCHOOL_GROUP_TITLE, emptySchoolGroup, schoolGroupIdFromState, toInput } from '../utils/schoolGroupUtils'
import { SCHOOL_GROUP_FIELD_LIMITS, schoolGroupSchema } from '../validators/SchoolGroup.validator'

/**
 * Add (`/add-school-group`) and edit (`/edit-school-group`, the id in `location.state`) a school group of the legacy school system: its name,
 * its schools (at least one) and its member logins. A save replaces the whole school and member lists of the group. Without Read/Write the
 * page opens in view mode (every control disabled, no Save).
 */
export default function SchoolGroupFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === SCHOOL_GROUP_PATHS.edit
  const id = isEdit ? schoolGroupIdFromState(location.state) : undefined
  const access = useFeatureAccess(SCHOOL_GROUP_PATHS.list)
  const details = useSchoolGroupDetails(id)
  const save = useSaveSchoolGroup(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<SchoolGroupFormValues>({
    resolver: zodResolver(schoolGroupSchema),
    defaultValues: emptySchoolGroup(),
    values: details.data ? details.data.values : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: SchoolGroupFormValues) => {
    setFormError(undefined)
    try {
      notify.result(SCHOOL_GROUP_TITLE, await save.mutateAsync(toInput(values, id)))
      void navigate(SCHOOL_GROUP_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SchoolGroupFormValues>) => {
    notify.error(SCHOOL_GROUP_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={SCHOOL_GROUP_PATHS.list} replace />
  if (details.isLoading) return <PageSpinner />
  if (details.error) return <Alert tone="danger" title={SCHOOL_GROUP_TITLE}>{errorMessage(details.error)}</Alert>
  if (isEdit && details.data && !details.data.found) return <Navigate to={SCHOOL_GROUP_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={SCHOOL_GROUP_TITLE} />
      <Form id="formSchoolGroup" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={SCHOOL_GROUP_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionGeneralInformation" title="General Information">
          <Grid cols={3} gap={6}>
            <FormTextField id="txtSchoolGroupName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={SCHOOL_GROUP_FIELD_LIMITS.name} />
            <FormMultiSelect id="ddlSchools" scrollable control={control} name="schools" label="Schools" required placeholder="Select schools" options={details.data?.schoolOptions ?? []} />
            <FormMultiSelect id="ddlGroupMembers" scrollable control={control} name="members" label="Group Members" placeholder="Select group members" options={details.data?.memberOptions ?? []} />
          </Grid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveSchoolGroup" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSchoolGroup" variant="outline" onClick={() => { void navigate(SCHOOL_GROUP_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
