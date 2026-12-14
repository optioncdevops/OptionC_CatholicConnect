import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateAIKnowledgeFieldSensitivity } from '../../hooks/useAIKnowledge'
import type { AIKnowledgeField, AIKnowledgePageKey, AIKnowledgeSensitivityFormValues } from '../../types/AIKnowledge.types'
import { AI_KNOWLEDGE_SENSITIVITY_OPTIONS, toSensitivityFormValues, toSensitivityInput } from '../../utils/aiKnowledgeUtils'
import { aiKnowledgeSensitivitySchema } from '../../validators/AIKnowledge.validator'

export interface AIKnowledgeSensitivityModalProps {
  /** The page of the draft the field belongs to. */
  pageKey: AIKnowledgePageKey
  /** The field whose sensitivity is changed. */
  field: AIKnowledgeField
  pageTitle: string
  onClose: () => void
}

/** "Set Sensitivity": how sensitive the data of one field of a draft page is (None, Personal, Sensitive or Restricted); the rules of the assistant use it. A refused save stays in the form. */
export function AIKnowledgeSensitivityModal({ pageKey, field, pageTitle, onClose }: AIKnowledgeSensitivityModalProps) {
  //#region Hooks
  const update = useUpdateAIKnowledgeFieldSensitivity()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIKnowledgeSensitivityFormValues>({
    resolver: zodResolver(aiKnowledgeSensitivitySchema),
    defaultValues: toSensitivityFormValues(field),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIKnowledgeSensitivityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toSensitivityInput(pageKey, field.code, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIKnowledgeSensitivityFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAIKnowledgeSensitivity" open onClose={onClose} title="Set Sensitivity" description={field.code}>
      <Form id="formAIKnowledgeSensitivity" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Fact id="txtSensitivityField" label="Field" value={field.labelEn} />
        <FormSelect id="ddlFieldSensitivity" control={control} name="sensitivity" label="Sensitivity" required clearable={false} searchable={false} placeholder="Select sensitivity" options={[...AI_KNOWLEDGE_SENSITIVITY_OPTIONS]} />
        <FormRequiredNote id="txtSensitivityRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveAIKnowledgeSensitivity" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIKnowledgeSensitivity" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
