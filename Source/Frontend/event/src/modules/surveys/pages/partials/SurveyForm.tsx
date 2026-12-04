import { useMemo, useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileUpload, Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, IconButton, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { SurveyImageTile } from '../../components/SurveyImage'
import { useCreateSurvey, useDeleteSurveyImage, useDeleteSurveyQuestion, useUpdateSurvey, useUploadSurveyImage } from '../../hooks/useSurveys'
import type { SurveyDetail, SurveyEventLookup, SurveyFormState, SurveyFormValues } from '../../types/Survey.types'
import { SURVEY_AUDIENCES, SURVEY_STATUSES, emptyQuestion, emptySurvey, toFormEventOptions, toFormValues, toInput } from '../../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, SURVEY_FILE_LIMITS, surveySchema, validateSurveyImage } from '../../validators/Survey.validator'
import { SurveyQuestionFields } from './SurveyQuestionFields'

export interface SurveyFormProps {
  /** The survey to edit; undefined for an add. */
  survey?: SurveyDetail
  /** The events of the parish for the event select. */
  events: SurveyEventLookup[]
  /** False for a Read Only role: every field is read only, no Save and no image change. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The survey builder, one for an add and an edit: the title, the event (or a default survey of the parish), the audience, the status, the cover
 * image (PNG or JPEG, at most 1 MB) and the whole list of questions with their options. The survey is saved first and the chosen image uploaded
 * with its id; a saved survey returns to the list. Once a response exists the event, the audience and the questions are read only (the API
 * answers 409 for a change): only the title, the status and the image change. The API checks every rule again.
 */
export function SurveyForm({ survey, events, canChange, pageTitle }: SurveyFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateSurvey()
  const update = useUpdateSurvey()
  const uploadImage = useUploadSurveyImage()
  const removeImage = useDeleteSurveyImage()
  const removeStoredQuestion = useDeleteSurveyQuestion()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemoveImage, setConfirmRemoveImage] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, formState: { errors, isSubmitting, isDirty } } = useForm<SurveyFormValues>({
    resolver: zodResolver(surveySchema),
    defaultValues: survey ? toFormValues(survey) : emptySurvey(),
  })
  const { fields, append, move, remove } = useFieldArray({ control, name: 'questions' })
  //#endregion

  //#region Functions
  const isLocked = survey?.isLocked ?? false
  const canChangeStructure = canChange && !isLocked
  const eventOptions = useMemo(() => toFormEventOptions(events), [events])
  const audienceOptions = useMemo(() => SURVEY_AUDIENCES.map((option) => ({ ...option, disabled: !canChangeStructure })), [canChangeStructure])
  const questionsError = errors.questions?.root?.message ?? errors.questions?.message
  const goToList = () => { void navigate('/surveys') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: SurveyFormValues) => {
    setFormError(undefined)
    const file = files[0]
    const fileProblem = file ? validateSurveyImage(file) : undefined
    if (fileProblem) {
      notify.warning(pageTitle, fileProblem)
      return
    }
    let id = survey?.id
    try {
      if (survey) {
        notify.result(pageTitle, await update.mutateAsync({ id: survey.id, input: toInput(values) }))
      } else {
        const result = await create.mutateAsync(toInput(values))
        notify.result(pageTitle, result)
        id = result.data
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (file && id !== undefined) {
      try {
        notify.result(pageTitle, await uploadImage.mutateAsync({ id, file }))
      } catch (e) {
        notify.failure(pageTitle, e)
        const editState: SurveyFormState = { id }
        if (!survey) void navigate('/edit-survey', { replace: true, state: editState })
        return
      }
    }
    goToList()
  }

  // A question that is already saved is deleted on the server at once (the API refuses when the survey has answers or this is its last question); a new one is only dropped from the form.
  const removeQuestion = (index: number) => {
    const questionId = getValues('questions')[index]?.serverId ?? 0
    if (!survey || questionId <= 0) {
      remove(index)
      return
    }

    removeStoredQuestion.mutate({ id: survey.id, questionId }, {
      onSuccess: (result) => { notify.result(pageTitle, result); remove(index) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (invalid: FieldErrors<SurveyFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }

  const confirmImageRemoval = () => {
    if (!survey) return
    removeImage.mutate(survey.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemoveImage(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemoveImage(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSurvey" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtSurveyRequiredNote" />
      <Show when={isLocked}>
        <Alert tone="warning" title={pageTitle}>This survey already has answers: only its title, its image and its status can change.</Alert>
      </Show>
      <FormSection id="sectionSurvey" title="Survey">
        <FormGrid cols={4}>
          <FormTextField control={control} id="txtSurveyTitle" name="title" label="Survey Title" required autoFocus placeholder="Enter survey title" maxLength={SURVEY_FIELD_LIMITS.title} disabled={!canChange} autoComplete="off" />
          <FormSelect control={control} id="ddlSurveyStatus" name="status" label="Status" required clearable={false} searchable={false} placeholder="Select status" options={[...SURVEY_STATUSES]} disabled={!canChange} />
          <FormSelect control={control} id="ddlSurveyEvent" name="eventId" label="Event" required clearable={false} placeholder="Select event" options={eventOptions} disabled={!canChangeStructure} />
          <FormRadioGroup control={control} id="rdoSurveyAudience" name="audience" legend="Audience" required inline options={audienceOptions} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionSurveyImage" title="Cover Image">
        {survey?.hasImage ? (
          <Grid cols={4}>
            <SurveyImageTile
              id={survey.id}
              title={survey.title}
              hasImage={survey.hasImage}
              actions={canChange && survey.hasImage ? <IconButton id="btnRemoveSurveyImage" label="Remove Image" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setConfirmRemoveImage(true) }} /> : undefined}
            />
          </Grid>
        ) : null}
        <Show when={!canChange && !survey?.hasImage}>
          <Text id="txtNoSurveyImage" tone="muted">No Cover Image Yet.</Text>
        </Show>
        <Show when={canChange}>
          <FileUpload
            id="fileSurveyImage"
            label={survey?.hasImage ? 'Replace Image' : 'Upload Image'}
            value={files}
            onChange={setFiles}
            extensions={SURVEY_FILE_LIMITS.extensions}
            maxSizeMb={SURVEY_FILE_LIMITS.imageMaxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </FormSection>

      <FormSection id="sectionSurveyQuestions" title="Questions">
        <SecondaryCard
          title="Questions"
          actions={
            <Show when={canChangeStructure && fields.length < SURVEY_FIELD_LIMITS.questionsMax}>
              <Button id="btnAddSurveyQuestion" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { append(emptyQuestion()) }}>Add Question</Button>
            </Show>
          }
        >
          <Stack gap={3}>
            {fields.map((field, index) => (
              <SurveyQuestionFields key={field.id} control={control} index={index} count={fields.length} disabled={!canChangeStructure} onMove={move} onRemove={removeQuestion} />
            ))}
            <Show when={questionsError}>
              <Text tone="danger" size="xs">{questionsError}</Text>
            </Show>
          </Stack>
        </SecondaryCard>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveSurvey" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelSurvey" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardSurvey" {...guard.dialogProps} />
      <ConfirmDialog
        id="dlgRemoveSurveyImage"
        open={confirmRemoveImage}
        title="Remove Image"
        message="Are you sure to remove the Cover Image of this survey? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={removeImage.isPending}
        onConfirm={confirmImageRemoval}
        onCancel={() => { setConfirmRemoveImage(false) }}
      />
    </Form>
  )
  //#endregion
}
