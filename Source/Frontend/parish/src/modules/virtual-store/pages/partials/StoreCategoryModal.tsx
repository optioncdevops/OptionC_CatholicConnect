import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateStoreCategory, useSaveStoreCategory } from '../../hooks/useVirtualStore'
import type { StoreCategory, StoreCategoryFormValues } from '../../types/VirtualStore.types'
import { emptyStoreCategory, toStoreCategoryFormValues, toStoreCategoryInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeCategorySchema } from '../../validators/VirtualStore.validator'

export interface StoreCategoryModalProps {
  open: boolean
  /** The category to edit; undefined for an add. */
  category?: StoreCategory
  pageTitle: string
  /** Called with the id of a new category once the lists are fetched again (the + of the item form selects it); given, the dialog only adds and leaves the item being edited as it is. */
  onSaved?: (id: number) => void
  onClose: () => void
}

interface StoreCategoryFormProps {
  category?: StoreCategory
  pageTitle: string
  onSaved?: (id: number) => void
  onClose: () => void
}

/** The fields of the dialog: the name and the description. A refused save stays in the form. */
function StoreCategoryForm({ category, pageTitle, onSaved, onClose }: StoreCategoryFormProps) {
  //#region Hooks
  const save = useSaveStoreCategory()
  const create = useCreateStoreCategory()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  // Display order and In Use are not asked here: an edit keeps the values the category has (In Use is changed with Inactive / Active in the grid), an add starts In Use with no order.
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreCategoryFormValues>({
    resolver: zodResolver(storeCategorySchema),
    defaultValues: category ? toStoreCategoryFormValues(category) : emptyStoreCategory(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreCategoryFormValues) => {
    setFormError(undefined)
    try {
      const input = toStoreCategoryInput(values, category?.id)
      const result = onSaved === undefined ? await save.mutateAsync(input) : await create.mutateAsync(input)
      notify.result(pageTitle, result)
      if (result.data !== null) onSaved?.(result.data)
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreCategoryFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStoreCategory" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtStoreCategoryName" name="name" label="Category Name" required autoFocus placeholder="Enter category name" maxLength={STORE_FIELD_LIMITS.categoryName} autoComplete="off" />
      <FormTextarea control={control} id="txtaStoreCategoryDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={STORE_FIELD_LIMITS.categoryDescription} />
      <FormRequiredNote id="txtStoreCategoryRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStoreCategory" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStoreCategory" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Add Category" / "Edit Category": a short form, so a dialog on the Categories tab (rule F-21). */
export function StoreCategoryModal({ open, category, pageTitle, onSaved, onClose }: StoreCategoryModalProps) {
  //#region Render
  return (
    <Modal id="dlgStoreCategory" open={open} onClose={onClose} title={category ? 'Edit Category' : 'Add Category'}>
      {open ? <StoreCategoryForm key={category?.id ?? 0} category={category} pageTitle={pageTitle} onSaved={onSaved} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
