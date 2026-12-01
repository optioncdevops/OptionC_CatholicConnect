import { useImperativeHandle, useState, type ReactNode, type Ref } from 'react'
import { ArrowDown, ArrowUp, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, IconButton, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useDeleteRegistrationQuestion, useSaveRegistrationForm } from '../../hooks/useRegistration'
import type { RegistrationForm, RegistrationFormValues, RegistrationSectionHandle } from '../../types/Registration.types'
import { emptyQuestion, toFormInput, toFormValues, toInputTypeOptions } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, needsOptions, registrationFormSchema } from '../../validators/Registration.validator'

export interface RegistrationFormEditorProps {
  eventId: number
  form: RegistrationForm
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** True for the box that draws the required-field note (the other one does not, so it shows once). */
  active: boolean
  /** The page's hold on this box: its Save, its Cancel and its unsaved changes. */
  handleRef: Ref<RegistrationSectionHandle>
  /** The registration settings fields (enable, most registrations, period), drawn at the top of the Registration section, above the form title. */
  leading?: ReactNode
  /** The last part of the last panel: the Save and Cancel bar of the page (rule F-21). */
  footer?: ReactNode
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
export function RegistrationFormEditor({ eventId, form, canChange, pageTitle, active, handleRef, leading, footer }: RegistrationFormEditorProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveRegistrationForm()
  const removeQuestion = useDeleteRegistrationQuestion()
  //#endregion

  //#region Functions
  /** The questions are read only once the event has attendees (the title and the description stay editable). */
  const canEditQuestions = canChange && !form.hasRegistrations
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [toDelete, setToDelete] = useState<PendingDelete | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty } } = useForm<RegistrationFormValues>({
    resolver: zodResolver(registrationFormSchema),
    defaultValues: toFormValues(form),
  })
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  const { fields, append, remove, move } = useFieldArray({ control, name: 'questions' })
  const questions = useWatch({ control, name: 'questions' })
  //#endregion

  //#region Functions
  const inputTypeOptions = toInputTypeOptions()
  const isFull = fields.length >= REGISTRATION_FIELD_LIMITS.questions
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationFormValues): Promise<boolean> => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toFormInput(values) }))
      return true
    } catch (e) {
      setFormError(errorMessage(e))
      return false
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  useImperativeHandle(handleRef, () => ({
    save: () => (canChange ? new Promise<boolean>((resolve) => { void handleSubmit((values) => onValid(values).then(resolve), (errors) => { onInvalid(errors); resolve(false) })() }) : Promise.resolve(true)),
    isDirty: () => isDirty,
    requestLeave: guard.requestLeave,
  }))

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
      <Show when={active}>
        <FormRequiredNote id="txtRegistrationRequiredNote" />
      </Show>
      <FormSection id="sectionRegistrationForm" title="Registration">
        {leading}
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtRegistrationTitle" name="title" label="Form Title" autoFocus placeholder="Enter form title" maxLength={REGISTRATION_FIELD_LIMITS.title} disabled={!canChange} autoComplete="off" />
          <FormTextarea control={control} id="txtaRegistrationDescription" name="description" label="Form Description" placeholder="Enter form description" maxLength={REGISTRATION_FIELD_LIMITS.description} showCount rows={2} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionRegistrationQuestions" title="Questions" footer={footer}>
        <SecondaryCard
          actions={
            <Show when={canEditQuestions}>
              <Button id="btnAddQuestion" size="sm" startIcon={<Icon as={Plus} />} disabled={isFull} onClick={() => { append(emptyQuestion()) }}>Add Question</Button>
            </Show>
          }
        >
          <Stack gap={4}>
            <Show when={fields.length === 0}>
              <Alert tone="info">First Name, Last Name and Email are asked automatically, so add only the extra questions you need.</Alert>
            </Show>
            <Show when={isFull && canEditQuestions}>
              <Text id="txtRegistrationQuestionLimit" tone="muted">{`The form has reached the limit of ${String(REGISTRATION_FIELD_LIMITS.questions)} questions. Delete one to add another.`}</Text>
            </Show>
            {fields.map((field, index) => {
              const number = String(index + 1)
              return (
                <TertiaryCard
                  key={field.id}
                  title={`Question ${number}`}
                  actions={
                    <Show when={canEditQuestions}>
                      <Row gap={1}>
                        <IconButton id={`ibtnMoveQuestionUp${number}`} label="Move Up" icon={<Icon as={ArrowUp} />} disabled={index === 0} onClick={() => { move(index, index - 1) }} />
                        <IconButton id={`ibtnMoveQuestionDown${number}`} label="Move Down" icon={<Icon as={ArrowDown} />} disabled={index === fields.length - 1} onClick={() => { move(index, index + 1) }} />
                        <IconButton id={`ibtnDeleteQuestion${number}`} label="Delete Question" tone="danger" icon={<Icon as={Trash2} />} onClick={() => { askRemove(index) }} />
                      </Row>
                    </Show>
                  }
                >
                  <FilterBar cols={3}>
                    <FormTextField control={control} id={`txtQuestionLabel${number}`} name={`questions.${index}.label`} label="Field Name" required placeholder="Enter field name" maxLength={REGISTRATION_FIELD_LIMITS.label} disabled={!canEditQuestions} autoComplete="off" />
                    <FormNativeSelect control={control} id={`ddlQuestionInputType${number}`} name={`questions.${index}.inputType`} label="Input Type" required placeholder="Select input type" options={inputTypeOptions} disabled={!canEditQuestions} />
                    <FilterAction>
                      <FormCheckbox control={control} id={`chkQuestionRequired${number}`} name={`questions.${index}.isRequired`} label="Required" disabled={!canEditQuestions} />
                    </FilterAction>
                    <Show when={needsOptions(questions[index]?.inputType ?? '')}>
                      <FormSpan>
                        <FormTextField
                          control={control}
                          id={`txtQuestionOptions${number}`}
                          name={`questions.${index}.options`}
                          label="Input Values"
                          required
                          placeholder="Enter input values separated by commas"
                          maxLength={REGISTRATION_FIELD_LIMITS.options}
                          disabled={!canEditQuestions}
                        />
                      </FormSpan>
                    </Show>
                  </FilterBar>
                </TertiaryCard>
              )
            })}
          </Stack>
        </SecondaryCard>
      </FormSection>

      <ConfirmDialog id="dlgDiscardRegistrationForm" {...guard.dialogProps} />

      <ConfirmDialog
        id="dlgDeleteRegistrationQuestion"
        open={toDelete !== null}
        title="Delete Question"
        message={toDelete ? `The Question "${toDelete.label}" Will Be Deleted Now. This Cannot Be Undone.` : ''}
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
