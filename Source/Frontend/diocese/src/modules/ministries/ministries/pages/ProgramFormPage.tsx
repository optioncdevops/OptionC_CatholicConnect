import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useProgram, useSaveProgram } from '../hooks/usePrograms'
import type { ProgramFormValues } from '../types/Program.types'
import { PROGRAM_OWNER } from '../utils/activityUtils'
import { ministryIdFromState } from '../utils/ministryUtils'
import { PROGRAM_PATHS, PROGRAM_TITLE, emptyProgram, toProgramFormValues, toProgramInput } from '../utils/programUtils'
import { PROGRAM_FIELD_LIMITS, PROGRAM_STATUS_OPTIONS, programSchema } from '../validators/Program.validator'
import { ActivitiesTab } from './partials/ActivitiesTab'

/**
 * Add and edit one program (legacy `view-program-details` add and edit): the name, the establishment date, the status, and the vision, mission and description. A saved program also
 * shows its activities (the same tab as the ministry bodies, served by `ProgramActivityController`); an activity is saved on its own page and not with the program.
 */
export default function ProgramFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === PROGRAM_PATHS.edit
  const id = isEdit ? ministryIdFromState(location.state) : undefined
  const access = useFeatureAccess(PROGRAM_PATHS.list)
  const existing = useProgram(id)
  const save = useSaveProgram(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<ProgramFormValues>({
    mode: 'onChange',
    resolver: zodResolver(programSchema),
    defaultValues: emptyProgram(),
    values: existing.data ? toProgramFormValues(existing.data) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ProgramFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PROGRAM_TITLE, await save.mutateAsync(toProgramInput(values)))
      void navigate(PROGRAM_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ProgramFormValues>) => {
    notify.error(PROGRAM_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={PROGRAM_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PROGRAM_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Program' : 'Add Program'} />
      <Form id="formProgram" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PROGRAM_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionProgramInformation" title="Basic Information">
          <FormGrid>
            <FormTextField id="txtProgramName" control={control} name="name" label="Program Name" required autoFocus placeholder="Enter program name" maxLength={PROGRAM_FIELD_LIMITS.name} />
            <FormTextField id="dtpProgramEstablishedOn" control={control} name="establishedOn" label="Establishment Date" type="date" wideYearRange required placeholder="Select establishment date" max={todayIsoDate()} />
            <FormSelect id="ddlProgramStatus" control={control} name="status" label="Status" required placeholder="Select status" options={[...PROGRAM_STATUS_OPTIONS]} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionProgramDetails" title="Vision, Mission And Description">
          <Grid cols={3} gap={6}>
            <FormTextarea id="txtaProgramVision" control={control} name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
            <FormTextarea id="txtaProgramMission" control={control} name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
            <FormTextarea id="txtaProgramDescription" control={control} name="description" label="Description" placeholder="Enter description" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
          </Grid>
        </FormSection>

        <Show when={id !== undefined}>
          <FormSection id="sectionProgramActivities" title="Activities">
            <ActivitiesTab owner={PROGRAM_OWNER} ownerId={id ?? 0} pageTitle={PROGRAM_TITLE} canWrite={access.canWrite} ownerIsActive />
          </FormSection>
        </Show>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveProgram" type="submit" variant="primary" loading={save.isPending}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelProgram" variant="outline" onClick={() => { void navigate(PROGRAM_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
