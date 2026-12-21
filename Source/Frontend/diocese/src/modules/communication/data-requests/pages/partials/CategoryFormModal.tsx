import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormRichTextEditor, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useInsertCategory, useInsertCategoryForForm } from '../../hooks/useDataRequests'
import type { CategoryFormValues } from '../../types/DataRequest.types'
import { DATA_REQUEST_TITLE, emptyCategory, toCategoryInput } from '../../utils/dataRequestUtils'
import { DATA_REQUEST_FIELD_LIMITS, categorySchema } from '../../validators/DataRequest.validator'

interface CategoryFormProps {
  /** Called with the saved name (trimmed) after the API added the category. */
  onSaved?: (name: string) => void
  onClose: () => void
}

/** The fields of the dialog: the name and the rich-text description. A refused save stays in the form. */
function CategoryForm({ onSaved, onClose }: CategoryFormProps) {
  //#region Hooks
  const insertFromList = useInsertCategory()
  const insertFromForm = useInsertCategoryForForm()
  // Opened from the request form (`onSaved`): the narrow refresh keeps the form's unsaved edits.
  const insert = onSaved ? insertFromForm : insertFromList
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CategoryFormValues>({ resolver: zodResolver(categorySchema), defaultValues: emptyCategory() })
  //#endregion

  //#region Handlers
  const onValid = async (values: CategoryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(DATA_REQUEST_TITLE, await insert.mutateAsync(toCategoryInput(values)))
      onSaved?.(values.name.trim())
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CategoryFormValues>) => {
    notify.error(DATA_REQUEST_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formCategory" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={DATA_REQUEST_TITLE}>
      <FormRequiredNote id="txtCategoryRequiredNote" placement="inline" />
      <FormTextField id="txtCategoryName" control={control} name="name" label="Category Name" placeholder="Enter category name" required autoFocus autoComplete="off" maxLength={DATA_REQUEST_FIELD_LIMITS.categoryName} />
      <FormRichTextEditor id="txtaCategoryDescription" control={control} name="description" label="Description" placeholder="Enter description" required minHeight={160} maxLength={DATA_REQUEST_FIELD_LIMITS.description} />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveCategory" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelCategory" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface CategoryFormModalProps {
  open: boolean
  /** Called with the saved name after the API added the category (the request form selects it); the dialog closes itself. */
  onSaved?: (name: string) => void
  onClose: () => void
}

/** "Add Category" (legacy category form, add only: the legacy API has no category update). */
export function CategoryFormModal({ open, onSaved, onClose }: CategoryFormModalProps) {
  //#region Render
  return (
    <Modal id="dlgAddCategory" open={open} onClose={onClose} title="Add Category" size="lg">
      <Show when={open}>
        <CategoryForm onSaved={onSaved} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
