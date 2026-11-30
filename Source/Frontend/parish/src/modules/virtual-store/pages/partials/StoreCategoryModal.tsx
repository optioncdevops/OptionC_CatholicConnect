import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveStoreCategory } from '../../hooks/useVirtualStore'
import type { StoreCategory, StoreCategoryFormValues } from '../../types/VirtualStore.types'
import { emptyStoreCategory, toStoreCategoryFormValues, toStoreCategoryInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeCategorySchema } from '../../validators/VirtualStore.validator'
import { InfoTip } from './InfoTip'

export interface StoreCategoryModalProps {
  open: boolean
  /** The category to edit; undefined for an add. */
  category?: StoreCategory
  pageTitle: string
  onClose: () => void
}

interface StoreCategoryFormProps {
  category?: StoreCategory
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name, the description, the display order and In Use (No hides the category and its items from the members). A refused save stays in the form. */
function StoreCategoryForm({ category, pageTitle, onClose }: StoreCategoryFormProps) {
  //#region Hooks
  const save = useSaveStoreCategory()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, watch, formState: { isSubmitting } } = useForm<StoreCategoryFormValues>({
    resolver: zodResolver(storeCategorySchema),
    defaultValues: category ? toStoreCategoryFormValues(category) : emptyStoreCategory(),
  })
  const hidesItems = !watch('isInUse') && (category?.totalItems ?? 0) > 0
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreCategoryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toStoreCategoryInput(values, category?.id)))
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
      <FormTextField control={control} id="txtStoreCategoryOrder" name="displayOrder" label="Display Order" placeholder="Enter display order" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.displayOrderDigits} hint="A whole number from 1 to 999. A category with no order is shown last, by name." autoComplete="off" />
      <Row gap={2}><FormSwitch control={control} id="chkStoreCategoryInUse" name="isInUse" label="In Use" /><InfoTip text="Turn this off to hide the category and its items from the members." /></Row>
      <Show when={hidesItems}>
        <Alert tone="warning" title={pageTitle}>Items In This Category Will Be Hidden From Members.</Alert>
      </Show>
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
export function StoreCategoryModal({ open, category, pageTitle, onClose }: StoreCategoryModalProps) {
  //#region Render
  return (
    <Modal id="dlgStoreCategory" open={open} onClose={onClose} title={category ? 'Edit Category' : 'Add Category'}>
      {open ? <StoreCategoryForm key={category?.id ?? 0} category={category} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
