import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type Control, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { ArrowLeft, Send } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, TertiaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { AI_FORM_FIELD_TYPE, type AIChatFieldError, type AIChatForm, type AIChatFormField, type AIChatFormFieldValues } from '../types/AIAssistant.types'
import { aiChatFormFieldId, emptyAIChatFormValues } from '../utils/aiAssistantUtils'
import { aiChatFormSchema } from '../validators/AIAssistant.validator'

/** The rows of a multi-line field of a form. */
const MULTILINE_ROWS = 5

export interface AIChatActionFormProps {
  form: AIChatForm
  /** The title of the panel; alerts and toasts carry it as their title (rule F-11). */
  pageTitle: string
  /** Sends the filled form; answers the values the API could not use (an empty list when the card was stored: the form then closes). */
  onPrepare: (form: AIChatForm, values: AIChatFormFieldValues) => Promise<AIChatFieldError[]>
  /** Goes back to the conversation without sending anything. */
  onCancel: () => void
  /** The form sits inside the conversation, under the assistant's answer (no Back To Chat button: Cancel closes it). */
  inline?: boolean
}

/** One field of the form: the control follows the kind the API sent (text, number, date, choice or flag), with its limits; the rules are the API's, checked again by it. */
function FormFieldControl({ field, control }: { field: AIChatFormField; control: Control<AIChatFormFieldValues> }) {
  //#region Render
  const hint = field.patternHint ? `Format: ${field.patternHint}` : undefined
  if (field.type === AI_FORM_FIELD_TYPE.flag) return <FormSwitch id={aiChatFormFieldId('chk', field.name)} control={control} name={field.name} label={field.label} />
  if (field.type === AI_FORM_FIELD_TYPE.choice) {
    return (
      <FormSelect
        id={aiChatFormFieldId('ddl', field.name)}
        control={control}
        name={field.name}
        label={field.label}
        required={field.required}
        clearable={!field.required}
        searchable={false}
        options={field.options.map((option) => ({ value: option, label: option }))}
      />
    )
  }
  if (field.type === AI_FORM_FIELD_TYPE.date) return <FormTextField id={aiChatFormFieldId('dtp', field.name)} control={control} name={field.name} label={field.label} required={field.required} type="date" />
  if (field.type === AI_FORM_FIELD_TYPE.number) return <FormTextField id={aiChatFormFieldId('txt', field.name)} control={control} name={field.name} label={field.label} required={field.required} type="number" min={field.min} max={field.max} step={1} autoComplete="off" />
  if (field.multiLine) return <FormTextarea id={aiChatFormFieldId('txta', field.name)} control={control} name={field.name} label={field.label} hint={hint} required={field.required} rows={MULTILINE_ROWS} maxLength={field.maxLength} showCount />
  return <FormTextField id={aiChatFormFieldId('txt', field.name)} control={control} name={field.name} label={field.label} hint={hint} required={field.required} maxLength={field.maxLength} autoComplete="off" />
  //#endregion
}

/**
 * The in-chat form of one change (a new announcement, a new vicariate): its fields are drawn from what the API sent, the values are checked here as a preview and again by the API with the rules of the change the
 * assistant prepares itself. Prepare stores an approval card; nothing is saved to the portal until the card is approved. A value the API refuses is shown under its field; a problem of the whole form is shown at the top.
 */
export function AIChatActionForm({ form, pageTitle, onPrepare, onCancel, inline = false }: AIChatActionFormProps) {
  //#region Form
  const { control, handleSubmit, setError, formState: { isSubmitting } } = useForm<AIChatFormFieldValues>({
    resolver: zodResolver(aiChatFormSchema(form)),
    defaultValues: emptyAIChatFormValues(form),
  })
  /** The problem of the whole form the API returned (a value the safety rules refused). */
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Handlers
  const onValid = async (values: AIChatFormFieldValues) => {
    setFormError(undefined)
    const errors = await onPrepare(form, values)
    for (const error of errors) {
      if (error.field === '') setFormError(error.message)
      else setError(error.field, { type: 'server', message: error.message })
    }
  }

  const onInvalid = (errors: FieldErrors<AIChatFormFieldValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <TertiaryCard id="cardAIChatForm" title={form.title} actions={inline ? undefined : <Button id="btnBackAIChatForm" size="xs" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={onCancel}>Back To Chat</Button>}>
      <Form id="formAIChatAction" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <Stack gap={4}>
          <Text size="xs" tone="muted">{`You can also make this change on ${form.pageTitle}. I will prepare it for your approval: nothing is saved until you approve it.`}</Text>
          {form.fields.map((field) => <FormFieldControl key={field.name} field={field} control={control} />)}
          <Row gap={2} justify="end">
            <Button id="btnCancelAIChatForm" variant="outline" disabled={isSubmitting} onClick={onCancel}>Cancel</Button>
            <Button id="btnPrepareAIChatForm" type="submit" variant="primary" startIcon={<Icon as={Send} />} loading={isSubmitting}>Prepare Change</Button>
          </Row>
        </Stack>
      </Form>
    </TertiaryCard>
  )
  //#endregion
}
