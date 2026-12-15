import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateStoreUnit, useSaveStoreUnit } from '../../hooks/useVirtualStore'
import type { StoreUnit, StoreUnitFormValues } from '../../types/VirtualStore.types'
import { emptyStoreUnit, toStoreUnitFormValues, toStoreUnitInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeUnitSchema } from '../../validators/VirtualStore.validator'

export interface StoreUnitModalProps {
  open: boolean
  /** The unit to edit; undefined for an add. */
  unit?: StoreUnit
  pageTitle: string
  /** Called with the id of a new unit once the lists are fetched again (the + of the item form selects it); given, the dialog only adds and leaves the item being edited as it is. */
  onSaved?: (id: number) => void
  onClose: () => void
}

interface StoreUnitFormProps {
  unit?: StoreUnit
  pageTitle: string
  onSaved?: (id: number) => void
  onClose: () => void
}

/** The field of the dialog: the unit name (a new unit is Active; Change Status in the grid switches it). A refused save stays in the form. */
function StoreUnitForm({ unit, pageTitle, onSaved, onClose }: StoreUnitFormProps) {
  //#region Hooks
  const save = useSaveStoreUnit()
  const create = useCreateStoreUnit()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreUnitFormValues>({
    resolver: zodResolver(storeUnitSchema),
    defaultValues: unit ? toStoreUnitFormValues(unit) : emptyStoreUnit(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreUnitFormValues) => {
    setFormError(undefined)
    try {
      const input = toStoreUnitInput(values, unit?.id)
      const result = onSaved === undefined ? await save.mutateAsync(input) : await create.mutateAsync(input)
      notify.result(pageTitle, result)
      if (result.data !== null) onSaved?.(result.data)
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreUnitFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStoreUnit" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtStoreUnitName" name="name" label="Unit Name" required autoFocus placeholder="Enter unit name" maxLength={STORE_FIELD_LIMITS.unitName} autoComplete="off" />
      <FormRequiredNote id="txtStoreUnitRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStoreUnit" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStoreUnit" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Add Unit" / "Edit Unit": a short form, so a dialog on the Unit tab of the Master page (rule F-21). */
export function StoreUnitModal({ open, unit, pageTitle, onSaved, onClose }: StoreUnitModalProps) {
  //#region Render
  return (
    <Modal id="dlgStoreUnit" open={open} onClose={onClose} title={unit ? 'Edit Unit' : 'Add Unit'}>
      {open ? <StoreUnitForm key={unit?.id ?? 0} unit={unit} pageTitle={pageTitle} onSaved={onSaved} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
