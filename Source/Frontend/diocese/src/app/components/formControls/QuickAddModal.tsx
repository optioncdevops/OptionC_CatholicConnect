import { Check, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors, type Resolver } from 'react-hook-form'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Button } from '@app/components/ui/Button'
import { Icon } from '@app/components/ui/Icon'
import { Modal } from '@app/components/ui/Modal'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { FormTextField } from './bound'
import { Form, FormActions } from './Form'
import { FormRequiredNote } from './FormRequiredNote'

/** The one field of a quick add: the name of the new option. */
export interface QuickAddValues {
  name: string
}

export interface QuickAddModalProps {
  open: boolean
  /** Stable id of the dialog (`dlgAdd{Item}`); the form, field and buttons derive their ids from it. */
  id: string
  /** Dialog title, Title Case ("Add Occupation"). */
  title: string
  /** The title of the page that opened it: the title of its toasts. */
  pageTitle: string
  /** Field label, Title Case ("Occupation"). */
  label: string
  /** Field placeholder, sentence case ("Enter occupation"). */
  placeholder: string
  /** The longest name the list takes (a limit of the page's validator). */
  maxLength: number
  /** The page's rules for the name (`zodResolver` of a schema in its validator). */
  resolver: Resolver<QuickAddValues>
  /** Saves the trimmed name through the page's own service; answers the new id. */
  onSave: (name: string) => Promise<ApiResult<number>>
  /** The API saved it: the page selects the new option (and closes the dialog). */
  onSaved: (id: number) => void
  onClose: () => void
}

/**
 * A small dialog that adds one option, by name, to a list a select chooses from, so the person does not leave the form they are filling in. It knows nothing about
 * the list: the page gives the texts, the limit, the rules and the save call, and selects the new id in `onSaved`. Toasts follow F-11 (the API's message); a refused
 * save keeps the dialog open.
 */
export function QuickAddModal({ open, id, title, pageTitle, label, placeholder, maxLength, resolver, onSave, onSaved, onClose }: QuickAddModalProps) {
  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<QuickAddValues>({ resolver, defaultValues: { name: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: QuickAddValues) => {
    try {
      const result = await onSave(values.name.trim())
      notify.result(pageTitle, result)
      onSaved(result.data)
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<QuickAddValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id={id} open={open} onClose={onClose} title={title} size="sm">
      <Form id={`${id}Form`} onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id={`${id}Name`} name="name" label={label} required autoFocus placeholder={placeholder} maxLength={maxLength} />
        <FormRequiredNote id={`${id}RequiredNote`} placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id={`${id}Save`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id={`${id}Cancel`} variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
