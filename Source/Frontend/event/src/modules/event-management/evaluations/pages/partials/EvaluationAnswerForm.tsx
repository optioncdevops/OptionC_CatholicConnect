import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useSaveEvaluation } from '../../hooks/useEvaluations'
import type { EvaluationForm, EvaluationFormValues } from '../../types/Evaluation.types'
import { toFormValues, toInput } from '../../utils/evaluationUtils'
import { evaluationSchema } from '../../validators/Evaluation.validator'
import { EvaluationQuestionField } from './EvaluationQuestionField'

export interface EvaluationAnswerFormProps {
  eventId: number
  /** The evaluation form of the event with the user's own answers. */
  form: EvaluationForm
  /** False for a Read Only role: every control is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The staff evaluation of one event: one control per question of the evaluation form (a text box, a radio group for a single choice, a checkbox
 * group for several), filled with the user's own earlier answers; a second save replaces them. A saved evaluation returns to the list. The API
 * checks every rule again.
 */
export function EvaluationAnswerForm({ eventId, form, canChange, pageTitle }: EvaluationAnswerFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveEvaluation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => evaluationSchema(form.survey.questions), [form.survey.questions])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<EvaluationFormValues>({
    resolver: zodResolver(schema),
    defaultValues: toFormValues(form),
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/event-evaluations') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: EvaluationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toInput(form, values) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (invalid: FieldErrors<EvaluationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formEventEvaluation" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtEventEvaluationRequiredNote" />
      <FormSection id="sectionEventEvaluation" title={form.survey.title}>
        {form.survey.questions.map((question, index) => (
          <EvaluationQuestionField key={question.id} control={control} index={index} question={question} canChange={canChange} />
        ))}
      </FormSection>
      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveEventEvaluation" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelEventEvaluation" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardEventEvaluation" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
