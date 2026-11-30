import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useFormationStages, useMemberFormation, useSaveFormationStage } from '../hooks/useMembers'
import type { FormationStage, FormationStageFormValues } from '../types/Member.types'
import { EMPTY_FORMATION_STAGE, MEMBER_PATHS, memberRecordFromState, toFormationStageFormValues, toFormationStageInput, toLookupOptions } from '../utils/memberUtils'
import { FORMATION_FIELD_LIMITS, formationStageSchema } from '../validators/Member.validator'

interface FormationStageFormProps {
  memberId: number
  /** The row to edit, or `undefined` to add one. */
  stage?: FormationStage
}

/** The form, once the edited row (if any) is read. */
function FormationStageForm({ memberId, stage }: FormationStageFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const stages = useFormationStages()
  const save = useSaveFormationStage()
  //#endregion

  //#region States
  const pageTitle = stage ? 'Edit Formation Stage' : 'Add Formation Stage'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<FormationStageFormValues>({
    resolver: zodResolver(formationStageSchema),
    defaultValues: stage ? toFormationStageFormValues(stage) : EMPTY_FORMATION_STAGE,
  })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goBack = () => { void navigate(MEMBER_PATHS.details, { state: { id: memberId, tab: 'formation' } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: FormationStageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toFormationStageInput(memberId, stage?.id ?? null, values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FormationStageFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formFormationStage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionFormationStage" title="Formation Stage">
          <FormGrid cols={3}>
            <FormSelect id="ddlFormationStage" control={control} name="formationStageId" label="Formation Stage" required placeholder="Select formation stage" searchable={false} options={toLookupOptions(stages.data ?? [])} loading={stages.isFetching} />
            <FormTextField id="txtFormationInstitution" control={control} name="institution" label="Institution" required autoFocus placeholder="Enter institution" maxLength={FORMATION_FIELD_LIMITS.institution} />
            <FormTextField id="txtFormationHeadOfInstitution" control={control} name="headOfInstitution" label="Head Of Institution" required placeholder="Enter head of institution" maxLength={FORMATION_FIELD_LIMITS.headOfInstitution} />
            <FormTextField id="dtpFormationDateFrom" control={control} name="dateFrom" label="Date From" type="date" required placeholder="Select date from" max={today} />
            <FormTextField id="dtpFormationDateTo" control={control} name="dateTo" label="Date To" type="date" required placeholder="Select date to" max={today} />
            <FormTextField id="txtFormationPlace" control={control} name="place" label="Place" placeholder="Enter place" maxLength={FORMATION_FIELD_LIMITS.place} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveFormationStage" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelFormationStage" variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add Formation Stage (`/add-formation-stage`) and Edit Formation Stage (`/edit-formation-stage`), opened from the Formation tab of Member Details with
 * `{ memberId, id }` in `location.state`, for the roles with the Formation right (the API checks it again): stage (of the congregation's type), institution,
 * head, Date From, Date To and place. Save and Cancel return to the Formation tab.
 */
export default function FormationStageFormPage() {
  const { pathname, state } = useLocation()
  const { canWrite } = useFeatureAccess(PORTAL_PATHS.formation)
  const isEdit = pathname === MEMBER_PATHS.editFormationStage
  const { memberId, id } = memberRecordFromState(state)
  const formation = useMemberFormation(isEdit ? (memberId ?? 0) : 0)
  if (memberId === undefined) return <Navigate to={MEMBER_PATHS.list} replace />
  if (!canWrite || (isEdit && id === undefined)) return <Navigate to={MEMBER_PATHS.details} state={{ id: memberId, tab: 'formation' }} replace />
  if (!isEdit) return <FormationStageForm memberId={memberId} />
  if (formation.isLoading) return <PageSpinner />
  const stage = formation.data?.stages.find((row) => row.id === id)
  if (formation.error || !stage) return <Alert tone="danger" title="Edit Formation Stage">{errorMessage(formation.error)}</Alert>
  return <FormationStageForm key={stage.id} memberId={memberId} stage={stage} />
}
