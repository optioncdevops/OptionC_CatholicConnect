import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateCategory, useUpdateCategory } from '../../hooks/useCategories'
import type { Category, CategoryFormValues } from '../../types/Category.types'
import { toCreateInput, toFormValues, toUpdateInput } from '../../utils/categoryUtils'
import { CATEGORY_FIELD_LIMITS, categorySchema } from '../../validators/Category.validator'

interface CategoryFormModalProps {
  open: boolean
  /** The row an edit was opened for; null for an add. */
  category: Category | null
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog; mounted only while the dialog is open, so every opening starts from the row (or empty). */
function CategoryForm({ category, pageTitle, onClose }: Omit<CategoryFormModalProps, 'open'>) {
  //#region Hooks
  const create = useCreateCategory()
  const update = useUpdateCategory()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CategoryFormValues>({ resolver: zodResolver(categorySchema), defaultValues: toFormValues(category) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: CategoryFormValues) => {
    try {
      const result = category ? await update.mutateAsync(toUpdateInput(category.categoryId, values)) : await create.mutateAsync(toCreateInput(values))
      notify.result(pageTitle, result)
      onClose()
    } catch (e) {
      // A refused save ("Could Not Save, Category Already Exists.") is an error toast titled with the page, as every other message of the page; the dialog stays open (owner request 2026-12-04).
      notify.error(pageTitle, errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CategoryFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formCategory" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }}>
      <FormRequiredNote id="txtCategoryRequiredNote" placement="inline" />
      <FormTextField id="txtCategoryName" control={control} name="categoryName" label="Category Name" required autoFocus placeholder="Enter category name" maxLength={CATEGORY_FIELD_LIMITS.categoryName} />
      <FormActions variant="inline">
        <Button id="btnSaveCategory" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelCategory" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** Add and Edit Category (legacy dialog of the category grid): one field, Category Name; the API's message as a toast, a refused save too (an error toast; the dialog stays open). */
export function CategoryFormModal({ open, onClose, category, ...rest }: CategoryFormModalProps) {
  return (
    <Modal id="dlgCategory" open={open} onClose={onClose} title={category ? 'Edit Category' : 'Add Category'} size="md">
      {open && <CategoryForm {...rest} category={category} onClose={onClose} />}
    </Modal>
  )
}
