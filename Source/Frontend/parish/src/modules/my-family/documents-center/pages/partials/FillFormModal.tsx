import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormRadioGroup, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCenterForm, useSubmitCenterForm } from '../../hooks/useDocumentCenter'
import type { CenterForm, CenterFormField, CenterFormValues } from '../../types/DocumentCenter.types'
import { YES_NO_ANSWER_OPTIONS, emptyCenterFormValues, fieldChoiceOptions, toCenterFormSubmitInput } from '../../utils/documentCenterUtils'
import { CENTER_FORM_FIELD_TYPE, CENTER_FORM_LIMITS, centerFieldName, centerFormSchema } from '../../validators/DocumentCenter.validator'

export interface FillFormModalProps {
  /** The Online Form document to fill. */
  documentId: number
  pageTitle: string
  onClose: () => void
}

/** The control of one field, by its type; `autoFocus` on the first one. */
function FormFieldControl({ field, control, autoFocus }: { field: CenterFormField; control: ReturnType<typeof useForm<CenterFormValues>>['control']; autoFocus: boolean }) {
  //#region Render
  const name = centerFieldName(field.id)
  const key = idToText(field.id)
  const hint = field.helpText ?? undefined
  const common = { control, name, label: field.label, required: field.isRequired, hint }
  switch (field.fieldType) {
    case CENTER_FORM_FIELD_TYPE.longText:
      return <FormTextarea {...common} id={`txtaFormField${key}`} placeholder="Enter your answer" rows={4} maxLength={CENTER_FORM_LIMITS.longAnswer} showCount />
    case CENTER_FORM_FIELD_TYPE.number:
      return <FormTextField {...common} id={`txtFormField${key}`} autoFocus={autoFocus} placeholder="Enter a number" inputMode="decimal" maxLength={CENTER_FORM_LIMITS.textAnswer} />
    case CENTER_FORM_FIELD_TYPE.date:
      return <FormTextField {...common} id={`dtpFormField${key}`} type="date" placeholder="Select date" />
    case CENTER_FORM_FIELD_TYPE.email:
      return <FormTextField {...common} id={`txtFormField${key}`} autoFocus={autoFocus} type="email" placeholder="Enter email" maxLength={CENTER_FORM_LIMITS.textAnswer} />
    case CENTER_FORM_FIELD_TYPE.phone:
      return <FormTextField {...common} id={`txtFormField${key}`} autoFocus={autoFocus} inputFormat="phone" placeholder="Enter phone" />
    case CENTER_FORM_FIELD_TYPE.singleChoice:
      return <FormSelect {...common} id={`ddlFormField${key}`} placeholder="Select an option" options={fieldChoiceOptions(field)} />
    case CENTER_FORM_FIELD_TYPE.multipleChoice:
      return <FormCheckboxGroup control={control} name={name} id={`chkFormField${key}`} legend={field.label} required={field.isRequired} options={fieldChoiceOptions(field)} />
    case CENTER_FORM_FIELD_TYPE.yesNo:
      return <FormRadioGroup control={control} name={name} id={`rdoFormField${key}`} legend={field.label} required={field.isRequired} inline options={YES_NO_ANSWER_OPTIONS} />
    default:
      return <FormTextField {...common} id={`txtFormField${key}`} autoFocus={autoFocus} placeholder="Enter your answer" maxLength={CENTER_FORM_LIMITS.textAnswer} />
  }
  //#endregion
}

/** The fields of one form; Save sends the answers, the API's message is the toast, a refusal (naming the field) stays in the form. */
function FillForm({ form, pageTitle, onClose }: { form: CenterForm; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const submit = useSubmitCenterForm()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => centerFormSchema(form.fields), [form.fields])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<CenterFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyCenterFormValues(form.fields),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: CenterFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await submit.mutateAsync(toCenterFormSubmitInput(form.id, form.fields, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CenterFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formFillForm" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Show when={form.description}>
        <Text tone="muted">{form.description}</Text>
      </Show>
      {form.fields.map((field, index) => <FormFieldControl key={field.id} field={field} control={control} autoFocus={index === 0} />)}
      <FormRequiredNote id="txtFillFormRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveFillForm" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelFillForm" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Fill Form of the Documents Center: an Online Form document's active fields, each drawn with the control of its type (text, long text, number, date, email,
 * phone, a select, checkboxes or Yes / No), checked by a schema built from the fields (the API checks every answer again). Read again every time it opens.
 */
export function FillFormModal({ documentId, pageTitle, onClose }: FillFormModalProps) {
  //#region Hooks
  const form = useCenterForm(documentId)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFillForm" open onClose={onClose} title={form.data?.title ?? 'Fill Form'} size="lg">
      <Show when={form.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={form.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(form.error)}</Alert>
      </Show>
      {form.data ? <FillForm form={form.data} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
