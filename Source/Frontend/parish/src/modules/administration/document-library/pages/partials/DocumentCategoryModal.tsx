import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDocumentCategory, useSaveDocumentCategory } from '../../hooks/useDocumentLibrary'
import type { DocumentCategoryFormValues, DocumentCategoryRow } from '../../types/DocumentLibrary.types'
import { emptyDocumentCategory, toDocumentCategoryFormValues, toDocumentCategoryInput } from '../../utils/documentLibraryUtils'
import { DOCUMENT_FIELD_LIMITS, documentCategorySchema } from '../../validators/DocumentLibrary.validator'

export interface DocumentCategoryModalProps {
  open: boolean
  /** The category to edit; undefined for an add. */
  categoryId?: number
  pageTitle: string
  onClose: () => void
}

interface DocumentCategoryFormProps {
  category?: DocumentCategoryRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name, the description, the display order (0 to 999) and Active. A refused save (a name already in use) stays in the form. */
function DocumentCategoryForm({ category, pageTitle, onClose }: DocumentCategoryFormProps) {
  //#region Hooks
  const save = useSaveDocumentCategory()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DocumentCategoryFormValues>({
    resolver: zodResolver(documentCategorySchema),
    defaultValues: category ? toDocumentCategoryFormValues(category) : emptyDocumentCategory(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: DocumentCategoryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toDocumentCategoryInput(category?.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<DocumentCategoryFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formDocumentCategory" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtCategoryName" name="name" label="Category Name" required autoFocus placeholder="Enter category name" maxLength={DOCUMENT_FIELD_LIMITS.categoryName} autoComplete="off" />
      <FormTextarea control={control} id="txtaCategoryDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={DOCUMENT_FIELD_LIMITS.categoryDescription} showCount />
      <FormTextField control={control} id="txtCategoryDisplayOrder" name="sortOrder" label="Display Order" required placeholder="Enter display order" inputMode="numeric" maxLength={DOCUMENT_FIELD_LIMITS.categorySortOrderText} hint="Categories are listed from the lowest number (0 to 999)." autoComplete="off" />
      <FormSwitch control={control} id="chkCategoryActive" name="isActive" label="Active" description="An inactive category and its documents are hidden from parishioners." />
      <FormRequiredNote id="txtCategoryRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveDocumentCategory" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDocumentCategory" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Add Category" / "Edit Category": a short form, so a dialog on the categories list (rule F-21). An edit reads the category again when the dialog opens. */
export function DocumentCategoryModal({ open, categoryId, pageTitle, onClose }: DocumentCategoryModalProps) {
  //#region Hooks
  const category = useDocumentCategory(open ? categoryId : undefined)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgDocumentCategory" open={open} onClose={onClose} title={categoryId === undefined ? 'Add Category' : 'Edit Category'}>
      {open && categoryId !== undefined && category.isLoading ? <PageSpinner /> : null}
      {open && categoryId !== undefined && category.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(category.error)}</Alert> : null}
      {open && (categoryId === undefined || category.data) ? <DocumentCategoryForm key={categoryId ?? 0} category={category.data} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
