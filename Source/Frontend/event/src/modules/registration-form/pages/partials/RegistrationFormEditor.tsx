import { useState } from 'react'
import { ArrowDown, ArrowUp, Plus, Save, Trash2, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDeleteRegistrationQuestion, useSaveRegistrationForm } from '../../hooks/useRegistration'
import type { RegistrationForm, RegistrationFormValues } from '../../types/Registration.types'
import { emptyQuestion, toFormInput, toFormValues, toInputTypeOptions } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, needsOptions, registrationFormSchema } from '../../validators/Registration.validator'

export interface RegistrationFormEditorProps {
  eventId: number
  form: RegistrationForm
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/** A saved question waiting for the delete confirmation: its place in the editor and its id. */
interface PendingDelete {
  index: number
  questionId: number
  label: string
}

/**
 * The registration form of the event: the title, the description and the custom questions (field name, input type, input values of a radio button
 * or a dropdown, required), in their order. Save sends the whole form (a question removed here is removed by the save); the trash icon of a saved
 * question deletes it at once after a confirmation, a new row is only taken out. The ids of the question rows are their place in the form (1 to 30).
 */
export function RegistrationFormEditor({ eventId, form, canChange, pageTitle }: RegistrationFormEditorProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveRegistrationForm()
  const removeQuestion = useDeleteRegistrationQuestion()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [toDelete, setToDelete] = useState<PendingDelete | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<RegistrationFormValues>({
    resolver: zodResolver(registrationFormSchema),
    defaultValues: toFormValues(form),
  })
  const { fields, append, remove, move } = useFieldArray({ control, name: 'questions' })
  const questions = useWatch({ control, name: 'questions' })
  //#endregion

  //#region Functions
  const inputTypeOptions = toInputTypeOptions()
  const isFull = fields.length >= REGISTRATION_FIELD_LIMITS.questions
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toFormInput(values) }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const askRemove = (index: number) => {
    const question = questions[index]
    if (!question) return
    if (question.questionId > 0) setToDelete({ index, questionId: question.questionId, label: question.label })
    else remove(index)
  }

  const confirmDelete = () => {
    if (!toDelete) return
    removeQuestion.mutate({ eventId, id: toDelete.questionId }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        remove(toDelete.index)
        setToDelete(null)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRegistration" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtRegistrationRequiredNote" />
      <FormSection id="sectionRegistrationForm" title="Form">
        <FormGrid cols={1}>
          <FormTextField control={control} id="txtRegistrationTitle" name="title" label="Form Title" autoFocus placeholder="Enter form title" maxLength={REGISTRATION_FIELD_LIMITS.title} disabled={!canChange} autoComplete="off" />
          <FormTextarea control={control} id="txtaRegistrationDescription" name="description" label="Form Description" placeholder="Enter form description" maxLength={REGISTRATION_FIELD_LIMITS.description} showCount rows={2} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionRegistrationQuestions" title="Questions" description={`At most ${String(REGISTRATION_FIELD_LIMITS.questions)} questions, shown to the participant in this order.`}>
        <SecondaryCard
          title="Questions"
          actions={
            <Show when={canChange}>
              <Button id="btnAddQuestion" size="sm" startIcon={<Icon as={Plus} />} disabled={isFull} onClick={() => { append(emptyQuestion()) }}>Add Question</Button>
            </Show>
          }
        >
          <Stack gap={4}>
            <Show when={fields.length === 0}>
              <Text id="txtRegistrationNoQuestions" tone="muted">No questions yet.</Text>
            </Show>
            {fields.map((field, index) => {
              const number = String(index + 1)
              return (
                <TertiaryCard
                  key={field.id}
                  title={`Question ${number}`}
                  actions={
                    <Show when={canChange}>
                      <Row gap={1}>
                        <IconButton id={`ibtnMoveQuestionUp${number}`} label="Move Up" icon={<Icon as={ArrowUp} />} disabled={index === 0} onClick={() => { move(index, index - 1) }} />
                        <IconButton id={`ibtnMoveQuestionDown${number}`} label="Move Down" icon={<Icon as={ArrowDown} />} disabled={index === fields.length - 1} onClick={() => { move(index, index + 1) }} />
                        <IconButton id={`ibtnDeleteQuestion${number}`} label="Delete Question" tone="danger" icon={<Icon as={Trash2} />} onClick={() => { askRemove(index) }} />
                      </Row>
                    </Show>
                  }
                >
                  <FormGrid>
                    <FormTextField control={control} id={`txtQuestionLabel${number}`} name={`questions.${index}.label`} label="Field Name" required placeholder="Enter field name" maxLength={REGISTRATION_FIELD_LIMITS.label} disabled={!canChange} autoComplete="off" />
                    <FormNativeSelect control={control} id={`ddlQuestionInputType${number}`} name={`questions.${index}.inputType`} label="Input Type" required placeholder="Select input type" options={inputTypeOptions} disabled={!canChange} />
                    <Show when={needsOptions(questions[index]?.inputType ?? '')}>
                      <FormSpan>
                        <FormTextField
                          control={control}
                          id={`txtQuestionOptions${number}`}
                          name={`questions.${index}.options`}
                          label="Input Values"
                          required
                          placeholder="Enter input values separated by commas"
                          hint="2 to 20 values separated by commas, like Small,Medium,Large."
                          maxLength={REGISTRATION_FIELD_LIMITS.options}
                          disabled={!canChange}
                        />
                      </FormSpan>
                    </Show>
                    <FormCheckbox control={control} id={`chkQuestionRequired${number}`} name={`questions.${index}.isRequired`} label="Required" disabled={!canChange} />
                  </FormGrid>
                </TertiaryCard>
              )
            })}
          </Stack>
        </SecondaryCard>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveRegistrationForm" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelRegistrationForm" variant="outline" onClick={() => { void navigate('/events') }} disabled={isSubmitting}>Cancel</Button>
      </FormActions>

      <ConfirmDialog
        id="dlgDeleteRegistrationQuestion"
        open={toDelete !== null}
        title="Delete Question"
        message={toDelete ? `The Question ${toDelete.label} Will Be Deleted Now. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={removeQuestion.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Form>
  )
  //#endregion
}
