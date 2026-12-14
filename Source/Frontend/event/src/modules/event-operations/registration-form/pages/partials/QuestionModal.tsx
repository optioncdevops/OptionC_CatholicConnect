import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormRequiredNote, FormTextField, FormSelect } from '@app/components/form'
import { FilterAction, FilterBar, Row, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { RegistrationQuestionFormValues } from '../../types/Registration.types'
import { emptyQuestion, toInputTypeOptions } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, REGISTRATION_MESSAGES, REGISTRATION_OPTION_SEPARATOR, needsOptions, questionSchema } from '../../validators/Registration.validator'

export interface QuestionModalProps {
  /** The question to edit; undefined for an add. */
  question?: RegistrationQuestionFormValues
  /** The field names of the other questions of the form (a field name can be used once). */
  otherLabels: readonly string[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  onSave: (question: RegistrationQuestionFormValues) => void
  onClose: () => void
}

/**
 * "Add Question" / "Edit Question" as a dialog: the field name, the input type, the required flag and, for a radio button or a dropdown, the input values
 * separated by commas, in one row. A saved question joins the grid of the registration form; the form itself is saved with the Save of the page.
 */
export function QuestionModal({ question, otherLabels, pageTitle, onSave, onClose }: QuestionModalProps) {
  //#region Form
  const { control, handleSubmit, setError } = useForm<RegistrationQuestionFormValues>({
    resolver: zodResolver(questionSchema),
    defaultValues: question ?? emptyQuestion(),
  })
  const inputType = useWatch({ control, name: 'inputType' })
  //#endregion

  //#region Handlers
  const onValid = (values: RegistrationQuestionFormValues) => {
    if (otherLabels.some((label) => label.trim().toLowerCase() === values.label.trim().toLowerCase())) {
      setError('label', { type: 'custom', message: REGISTRATION_MESSAGES.labelDuplicate })
      return
    }
    onSave({ ...values, label: values.label.trim(), options: needsOptions(values.inputType) ? values.options.trim() : '' })
  }

  const onInvalid = (errors: FieldErrors<RegistrationQuestionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgQuestion" open onClose={onClose} title={question ? 'Edit Question' : 'Add Question'} size="xl">
      <Form id="formQuestion" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <Row justify="end">
          <FormRequiredNote id="txtQuestionRequiredNote" placement="inline" />
        </Row>
        <FilterBar cols={3}>
          <FormTextField control={control} id="txtQuestionLabel" name="label" label="Field Name" required autoFocus placeholder="Enter field name" maxLength={REGISTRATION_FIELD_LIMITS.label} autoComplete="off" />
          <FormSelect control={control} id="ddlQuestionInputType" name="inputType" label="Input Type" required placeholder="Select input type" options={toInputTypeOptions()} clearable={false} searchable={false} />
          <Show when={needsOptions(inputType)}>
            <FormTextField
              control={control}
              id="txtQuestionOptions"
              name="options"
              label="Input Values"
              required
              placeholder={`Separate with ${REGISTRATION_OPTION_SEPARATOR}  e.g. Small, Medium, Large`}
              hint="Separate the values with a comma (,)."
              maxLength={REGISTRATION_FIELD_LIMITS.options}
            />
          </Show>
          <FilterAction>
            <FormCheckbox control={control} id="chkQuestionRequired" name="isRequired" label="Required" />
          </FilterAction>
        </FilterBar>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveQuestion" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelQuestion" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
