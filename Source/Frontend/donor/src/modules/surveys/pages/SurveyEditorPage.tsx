import { useMemo, useState } from 'react'
import { Plus, Save, X, CircleHelp, ClipboardList } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormSelect, FormTextField, InputField } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateSurvey, useDefaultSurveyKey, useSurvey, useSurveyEventPicker, useUpdateSurvey, useUploadSurveyImage } from '../hooks/useSurveys'
import type { SurveyFormValues } from '../types/Survey.types'
import {
  SURVEY_PATHS, emptyQuestion, emptySurvey, eventOptions, optionsErrorOf, surveyIdFromState, toCreateInput, toSurveyFormValues, toUpdateInput,
} from '../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, SURVEY_MESSAGES, canAddQuestion, surveySchema, validateSurveyImage } from '../validators/Survey.validator'
import { SurveyImageField } from './partials/SurveyImageField'
import { SurveyQuestionEditor } from './partials/SurveyQuestionEditor'

/**
 * Create Survey / Edit Survey (`/survey-editor`, Admin, the survey in `location.state`; legacy `admin-survey`) and Default Survey
 * (`/default-survey`, Admin, from the Default Survey tab of Survey Details; legacy `default-survey` of the SuperAdmin: no event, the
 * organisation's own default survey loaded by `Survey/GetDefault`, created when none exists; one per organisation since script 070). The image (optional), the Survey Title, the event (required on a create, read only in edit) and the questions; a deleted
 * question is removed on Save. Save creates or updates the survey, then uploads a newly chosen image, then reports and goes back to the list
 * (the Default Survey page stays, as the legacy reloads it).
 */
export default function SurveyEditorPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isDefault = pathname === SURVEY_PATHS.defaultSurvey
  const access = useFeatureAccess(SURVEY_PATHS.list)
  const defaultKey = useDefaultSurveyKey(isDefault)
  const surveyId = isDefault ? (defaultKey.data !== undefined && defaultKey.data > 0 ? defaultKey.data : undefined) : surveyIdFromState(routeState)
  const isEdit = surveyId !== undefined
  const existing = useSurvey(surveyId)
  const picker = useSurveyEventPicker(!isDefault && !isEdit)
  const create = useCreateSurvey()
  const update = useUpdateSurvey()
  const upload = useUploadSurveyImage()
  //#endregion

  //#region States
  const pageTitle = isDefault ? 'Default Survey' : isEdit ? 'Edit Survey' : 'Create Survey'
  const [formError, setFormError] = useState<string>()
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [sequence, setSequence] = useState(2)
  const [toRemove, setToRemove] = useState<number | null>(null)
  const survey = existing.data
  const loadError = defaultKey.error ?? existing.error ?? picker.error
  //#endregion

  //#region Form
  const schema = useMemo(() => surveySchema(!isDefault && !isEdit), [isDefault, isEdit])
  const { control, handleSubmit, formState: { isSubmitting, errors } } = useForm<SurveyFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptySurvey(),
    values: survey ? toSurveyFormValues(survey) : undefined,
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'questions', keyName: 'fieldKey' })
  //#endregion

  //#region Handlers
  const handleFiles = (next: File[]) => {
    setFiles(next)
    setFileError(undefined)
  }

  const handleAddQuestion = () => {
    append(emptyQuestion(sequence))
    setSequence((current) => current + 1)
  }

  const confirmRemove = () => {
    if (toRemove !== null) remove(toRemove)
    setToRemove(null)
  }

  const handleValid = async (values: SurveyFormValues) => {
    const file = files[0]
    const fileProblem = file ? validateSurveyImage(file) : undefined
    if (fileProblem) {
      setFileError(fileProblem)
      notify.error(pageTitle, fileProblem)
      return
    }
    setFormError(undefined)
    try {
      let savedId = surveyId ?? 0
      if (surveyId === undefined) {
        const created = await create.mutateAsync(toCreateInput(values, isDefault))
        savedId = created.data.surveyId
        notify.result(pageTitle, created)
      } else {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(surveyId, values)))
      }
      if (file) {
        try {
          await upload.mutateAsync({ surveyId: savedId, file })
          setFiles([])
        } catch (e) {
          notify.failure(pageTitle, e)
        }
      }
      if (!isDefault) void navigate(SURVEY_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (invalid: FieldErrors<SurveyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(invalid)) }

  const handleCancel = () => { void navigate(SURVEY_PATHS.list) }
  //#endregion

  //#region Render
  if (defaultKey.isLoading || existing.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Show when={loadError}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
      </Show>
      <Form id="formSurvey" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionSurveyDetails" icon={<Icon as={ClipboardList} />} title="Survey Details">
          <Stack gap={5}>
            <FormGrid cols={isDefault ? 1 : 2}>
              <FormTextField
                id="txtSurveyTitle"
                control={control}
                name="surveyTitle"
                label="Survey Title"
                required
                autoFocus
                disabled={!access.canWrite}
                placeholder="Enter survey title"
                maxLength={SURVEY_FIELD_LIMITS.surveyTitle}
              />
              <Show when={!isDefault}>
                <Show
                  when={isEdit}
                  fallback={<FormSelect id="ddlEvent" control={control} name="eventId" label="Events" required clearable={false} disabled={picker.isLoading} placeholder="Select events" options={eventOptions(picker.data ?? [])} />}
                >
                  <InputField id="txtEventName" name="txtEventName" label="Events" placeholder="Select events" value={survey?.eventName ?? ''} disabled readOnly />
                </Show>
              </Show>
            </FormGrid>
            <SurveyImageField surveyId={surveyId ?? 0} hasImage={survey?.hasImage === true} files={files} onChange={handleFiles} error={fileError} disabled={!access.canWrite} />
          </Stack>
        </FormSection>
        <FormSection id="sectionSurveyQuestions" icon={<Icon as={CircleHelp} />} title="Questions">
          <Stack gap={4}>
            {fields.map((field, index) => (
              <SurveyQuestionEditor
                key={field.fieldKey}
                control={control}
                index={index}
                rowKey={field.rowKey}
                hasAnswers={field.hasAnswers}
                canWrite={access.canWrite}
                canRemove={fields.length > 1}
                optionsError={optionsErrorOf(errors, index)}
                onRemove={setToRemove}
              />
            ))}
            <Show when={errors.questions?.message ?? errors.questions?.root?.message}>
              <Text id="txtQuestionsError" tone="danger">{errors.questions?.message ?? errors.questions?.root?.message}</Text>
            </Show>
            <Show when={access.canWrite}>
              <Row>
                <Button id="btnAddQuestion" variant="outline" startIcon={<Icon as={Plus} />} disabled={!canAddQuestion(fields.length)} onClick={handleAddQuestion}>Add Question</Button>
              </Row>
              <Show when={!canAddQuestion(fields.length)}>
                <Text id="txtQuestionsFull" tone="muted">{SURVEY_MESSAGES.questionsTooMany}</Text>
              </Show>
            </Show>
          </Stack>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveSurvey" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelSurvey" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
      <ConfirmDialog
        id="dlgDeleteQuestion"
        open={toRemove !== null}
        title="Delete Question"
        message="Are you sure to delete this Question?"
        confirmLabel="Delete"
        tone="danger"
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Stack>
  )
  //#endregion
}
