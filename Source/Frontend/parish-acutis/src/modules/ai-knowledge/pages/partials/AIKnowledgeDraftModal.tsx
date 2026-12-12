import { useState } from 'react'
import { Plus, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateAIKnowledgeDraft } from '../../hooks/useAIKnowledge'
import type { AIKnowledgeDraftFormValues } from '../../types/AIKnowledge.types'
import { AI_KNOWLEDGE_COPY_OPTIONS, aiKnowledgePortalLabel, emptyAIKnowledgeDraft, toDraftInput } from '../../utils/aiKnowledgeUtils'
import { AI_KNOWLEDGE_FIELD_LIMITS, aiKnowledgeDraftSchema } from '../../validators/AIKnowledge.validator'

export interface AIKnowledgeDraftModalProps {
  /** The portal the draft is for. */
  portalCode: string
  pageTitle: string
  /** A draft was opened: the id of the new version. */
  onCreated: (versionId: number) => void
  /** A draft was already open for the portal: its id and the API's message. */
  onExisting: (versionId: number, message: string) => void
  onClose: () => void
}

/** "Create Draft": opens a draft of the portal, as a copy of the Published version or empty, with an optional build label. A refused call stays in the form. */
export function AIKnowledgeDraftModal({ portalCode, pageTitle, onCreated, onExisting, onClose }: AIKnowledgeDraftModalProps) {
  //#region Hooks
  const create = useCreateAIKnowledgeDraft()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIKnowledgeDraftFormValues>({
    resolver: zodResolver(aiKnowledgeDraftSchema),
    defaultValues: emptyAIKnowledgeDraft(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIKnowledgeDraftFormValues) => {
    setFormError(undefined)
    try {
      const result = await create.mutateAsync(toDraftInput(portalCode, values))
      notify.result(pageTitle, result)
      const { existingDraftId } = result.data
      if (typeof existingDraftId === 'number') onExisting(existingDraftId, result.statusMessage)
      else onCreated(result.data.id)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIKnowledgeDraftFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAIKnowledgeDraft" open onClose={onClose} title="Create Draft" description="A draft is edited and reviewed before it is published. Only one draft can be open for a portal.">
      <Form id="formAIKnowledgeDraft" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Fact id="txtDraftPortal" label="Portal" value={aiKnowledgePortalLabel(portalCode)} />
        <FormRadioGroup id="rdoDraftCopy" control={control} name="copyPublished" legend="Start From" required options={[...AI_KNOWLEDGE_COPY_OPTIONS]} />
        <FormTextField id="txtDraftBuildLabel" control={control} name="buildLabel" label="Build Label" autoFocus placeholder="Enter build label" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.buildLabel} autoComplete="off" hint="A short note that names this draft in the version list." />
        <FormRequiredNote id="txtDraftRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Plus} />} id="btnCreateAIKnowledgeDraft" type="submit" variant="primary" loading={isSubmitting}>Create Draft</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIKnowledgeDraft" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
