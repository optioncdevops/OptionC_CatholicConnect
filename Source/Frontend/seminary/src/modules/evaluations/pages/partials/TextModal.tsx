import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Check, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { TextValues } from '../../types/Evaluations.types'
import { textSchema } from '../../validators/Evaluations.validator'

export interface TextModalProps {
  /** Id of the dialog (`dlgWaiveSelf`); its form is `{id}Form` and its buttons `{id}Confirm` / `{id}Cancel`. */
  id: string
  open: boolean
  title: string
  description?: string
  /** A warning shown above the text (the internal-forum rule of a comment). */
  warning?: string
  label: string
  placeholder: string
  confirmLabel: string
  limit: number
  requiredMessage: string
  saving: boolean
  tone?: 'primary' | 'danger'
  onConfirm: (text: string) => void
  onClose: () => void
}

/** A dialog that asks for one required text (a waive reason, send-back comments, a comment, a refusal response), then confirms. */
export function TextModal({ id, open, title, description, warning, label, placeholder, confirmLabel, limit, requiredMessage, saving, tone = 'primary', onConfirm, onClose }: TextModalProps) {
  //#region Form
  const schema = useMemo(() => textSchema(limit, requiredMessage), [limit, requiredMessage])
  const { control, handleSubmit, reset } = useForm<TextValues>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { text: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset({ text: '' }) }, [open, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => { onConfirm(values.text.trim()) }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id={id}
      open={open}
      onClose={onClose}
      title={title}
      description={description}
      footer={(
        <>
          <Button id={`${id}Confirm`} type="submit" form={`${id}Form`} variant={tone === 'danger' ? 'danger' : 'primary'} startIcon={<Icon as={Check} />} loading={saving}>{confirmLabel}</Button>
          <Button id={`${id}Cancel`} variant="outline" startIcon={<Icon as={X} />} disabled={saving} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id={`${id}Form`} onSubmit={(e) => { void submit(e) }}>
        <Show when={warning}>
          <Alert tone="warning" title="Observable Practice Only">{warning}</Alert>
        </Show>
        <FormTextarea control={control} id={`${id}Text`} name="text" label={label} placeholder={placeholder} rows={4} maxLength={limit} showCount required />
      </Form>
    </Modal>
  )
  //#endregion
}
