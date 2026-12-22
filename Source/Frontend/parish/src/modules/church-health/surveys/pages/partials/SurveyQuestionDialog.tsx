import { useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSwitch, FormTextField } from '@app/components/formControls'
import { FilterAction, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, IconButton, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateSurveyQuestion, useSurveyQuestion, useUpdateSurveyQuestion } from '../../hooks/useSurveys'
import type { SurveyQuestion, SurveyQuestionFormValues } from '../../types/Survey.types'
import { SURVEY_FIELD_TYPE_OPTIONS, emptySurveyQuestion, toSurveyQuestionFormValues, toSurveyQuestionInput, toSurveyQuestionUpdateInput } from '../../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, isChoiceFieldType, surveyQuestionSchema } from '../../validators/Survey.validator'

interface QuestionFormProps {
  surveyId: number
  /** The question to edit; undefined for an add. */
  question?: SurveyQuestion
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the question, the field type (Text, Single Choice, Multiple Choice), the order (empty for the next one), whether an answer is
 * required and, for a choice question, its options (2 to 20, in their order). A refused save stays in the form.
 */
function QuestionForm({ surveyId, question, pageTitle, onClose }: QuestionFormProps) {
  //#region Hooks
  const create = useCreateSurveyQuestion()
  const update = useUpdateSurveyQuestion()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SurveyQuestionFormValues>({
    resolver: zodResolver(surveyQuestionSchema),
    defaultValues: question ? toSurveyQuestionFormValues(question) : emptySurveyQuestion(),
  })
  const { fields, append, remove } = useFieldArray({ control, name: 'options', keyName: 'key' })
  const fieldType = useWatch({ control, name: 'fieldType' })
  const isChoice = isChoiceFieldType(fieldType)
  //#endregion

  //#region Handlers
  const onValid = async (values: SurveyQuestionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, question ? await update.mutateAsync(toSurveyQuestionUpdateInput(question.id, surveyId, values)) : await create.mutateAsync(toSurveyQuestionInput(surveyId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SurveyQuestionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSurveyQuestion" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtQuestion" name="questionText" label="Question" required autoFocus placeholder="Enter question" maxLength={SURVEY_FIELD_LIMITS.question} />
      <FormRadioGroup control={control} id="rdoFieldType" name="fieldType" legend="Field Type" required inline options={[...SURVEY_FIELD_TYPE_OPTIONS]} />
      <FormGrid cols={2}>
        <FormTextField control={control} id="txtQuestionOrder" name="sortOrder" label="Order" inputMode="numeric" placeholder="Enter order" maxLength={SURVEY_FIELD_LIMITS.sortOrderDigits} hint="Leave empty to add the question at the end." />
        <FormSwitch control={control} id="chkQuestionRequired" name="isRequired" label="Answer Required" description="The person answering cannot skip this question." />
      </FormGrid>
      <Show when={isChoice}>
        <FormSection level="secondary" id="sectionOptions" title="Options" description={`Between ${SURVEY_FIELD_LIMITS.optionsMin} and ${SURVEY_FIELD_LIMITS.optionsMax} different options, in the order they are shown.`}>
          <Stack gap={3}>
            {fields.map((field, index) => (
              <Row key={field.key} align="end">
                <FormTextField control={control} id={`txtOption${index + 1}`} name={`options.${index}.text`} label={`Option ${index + 1}`} required placeholder="Enter option" maxLength={SURVEY_FIELD_LIMITS.option} />
                <FilterAction><IconButton id={`ibtnRemoveOption${index + 1}`} label="Remove Option" tone="danger" icon={<Icon as={Trash2} />} disabled={fields.length <= SURVEY_FIELD_LIMITS.optionsMin} onClick={() => { remove(index) }} /></FilterAction>
              </Row>
            ))}
            <Row>
              <Button id="btnAddOption" variant="outline" startIcon={<Icon as={Plus} />} disabled={fields.length >= SURVEY_FIELD_LIMITS.optionsMax} onClick={() => { append({ text: '' }) }}>Add Option</Button>
            </Row>
          </Stack>
        </FormSection>
      </Show>
      <FormRequiredNote id="txtQuestionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveQuestion" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelQuestion" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface SurveyQuestionDialogProps {
  surveyId: number
  open: boolean
  /** The id of the question to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add Question" / "Edit Question" of the Questions card. An edit reads the question with its options from the API first. */
export function SurveyQuestionDialog({ surveyId, open, editId, pageTitle, onClose }: SurveyQuestionDialogProps) {
  //#region Hooks
  const existing = useSurveyQuestion(editId)
  const waiting = editId !== undefined && existing.isLoading
  const failure = editId !== undefined ? existing.error : null
  //#endregion

  //#region Render
  return (
    <Modal id="dlgSurveyQuestion" open={open} onClose={onClose} title={editId === undefined ? 'Add Question' : 'Edit Question'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={failure}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(failure)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <QuestionForm key={editId ?? 0} surveyId={surveyId} question={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
