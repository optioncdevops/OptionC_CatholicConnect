import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateAIKnowledgePage } from '../../hooks/useAIKnowledge'
import type { AIKnowledgePageDetail, AIKnowledgePageFormValues } from '../../types/AIKnowledge.types'
import { toPageFormValues, toPageUpdateInput } from '../../utils/aiKnowledgeUtils'
import { AI_KNOWLEDGE_FIELD_LIMITS, aiKnowledgePageSchema } from '../../validators/AIKnowledge.validator'

export interface AIKnowledgePageEditModalProps {
  /** The page of the draft to edit. */
  page: AIKnowledgePageDetail
  pageTitle: string
  onClose: () => void
}

/** "Edit Page": the staff text of a page of a draft, the Spanish title and the purposes in both languages. The English title comes from the menu and is read-only. A refused save stays in the form. */
export function AIKnowledgePageEditModal({ page, pageTitle, onClose }: AIKnowledgePageEditModalProps) {
  //#region Hooks
  const update = useUpdateAIKnowledgePage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIKnowledgePageFormValues>({
    resolver: zodResolver(aiKnowledgePageSchema),
    defaultValues: toPageFormValues(page),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIKnowledgePageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toPageUpdateInput({ versionId: page.versionId, pageCode: page.code }, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIKnowledgePageFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAIKnowledgePageEdit" open onClose={onClose} title="Edit Page" description={page.code} size="lg">
      <Form id="formAIKnowledgePage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Fact id="txtPageEditTitleEn" label="Title (English)" value={page.titleEn} />
        <FormTextField id="txtPageEditTitleEs" control={control} name="titleEs" label="Title (Spanish)" required autoFocus placeholder="Enter title in Spanish" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.title} autoComplete="off" />
        <FormTextarea id="txtaPageEditPurposeEn" control={control} name="purposeEn" label="Purpose (English)" rows={3} placeholder="Enter purpose in English" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.purpose} showCount hint="What the page is for, on one line." />
        <FormTextarea id="txtaPageEditPurposeEs" control={control} name="purposeEs" label="Purpose (Spanish)" rows={3} placeholder="Enter purpose in Spanish" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.purpose} showCount />
        <FormRequiredNote id="txtPageEditRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveAIKnowledgePage" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIKnowledgePage" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
