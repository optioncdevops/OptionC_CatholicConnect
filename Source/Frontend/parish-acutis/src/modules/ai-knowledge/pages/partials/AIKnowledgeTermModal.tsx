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
import { useSaveAIKnowledgeTerm } from '../../hooks/useAIKnowledge'
import type { AIKnowledgeTerm, AIKnowledgeTermFormValues } from '../../types/AIKnowledge.types'
import { emptyAIKnowledgeTerm, toTermFormValues, toTermInput } from '../../utils/aiKnowledgeUtils'
import { AI_KNOWLEDGE_FIELD_LIMITS, aiKnowledgeTermSchema } from '../../validators/AIKnowledge.validator'

export interface AIKnowledgeTermModalProps {
  /** The draft the term is saved into. */
  versionId: number
  /** The term to edit; undefined for an add. */
  term?: AIKnowledgeTerm
  pageTitle: string
  onClose: () => void
}

/** "Add Term" / "Edit Term": a glossary term of the draft with its Spanish form, meanings and synonyms. The English term is the key, so it is shown read-only on an edit. A refused save stays in the form. */
export function AIKnowledgeTermModal({ versionId, term, pageTitle, onClose }: AIKnowledgeTermModalProps) {
  //#region Hooks
  const isEdit = term !== undefined
  const save = useSaveAIKnowledgeTerm()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIKnowledgeTermFormValues>({
    resolver: zodResolver(aiKnowledgeTermSchema),
    defaultValues: term ? toTermFormValues(term) : emptyAIKnowledgeTerm(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIKnowledgeTermFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toTermInput(versionId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIKnowledgeTermFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAIKnowledgeTerm" open onClose={onClose} title={isEdit ? 'Edit Term' : 'Add Term'} size="lg">
      <Form id="formAIKnowledgeTerm" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        {isEdit
          ? <Fact id="txtTermEnFixed" label="Term (English)" value={term.termEn} />
          : <FormTextField id="txtTermEn" control={control} name="termEn" label="Term (English)" required autoFocus placeholder="Enter term in English" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.term} autoComplete="off" hint="The English term is the key of the entry. It cannot be changed after saving." />}
        <FormTextField id="txtTermEs" control={control} name="termEs" label="Term (Spanish)" required autoFocus={isEdit} placeholder="Enter term in Spanish" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.term} autoComplete="off" />
        <FormTextarea id="txtaTermMeaningEn" control={control} name="meaningEn" label="Meaning (English)" rows={2} placeholder="Enter meaning in English" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.meaning} showCount />
        <FormTextarea id="txtaTermMeaningEs" control={control} name="meaningEs" label="Meaning (Spanish)" rows={2} placeholder="Enter meaning in Spanish" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.meaning} showCount />
        <FormTextField id="txtTermSynonyms" control={control} name="synonyms" label="Synonyms" placeholder="Enter synonyms" maxLength={AI_KNOWLEDGE_FIELD_LIMITS.synonyms} autoComplete="off" hint="Other words people use for the same thing, separated by commas." />
        <FormRequiredNote id="txtTermRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveAIKnowledgeTerm" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAIKnowledgeTerm" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
