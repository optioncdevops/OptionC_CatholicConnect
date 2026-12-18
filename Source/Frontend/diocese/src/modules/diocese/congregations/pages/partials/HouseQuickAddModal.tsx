import { zodResolver } from '@hookform/resolvers/zod'
import { Check, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCongregationHouseOptions, useCreateCongregationHouse } from '../../hooks/useCongregationDetails'
import type { CongregationHouseQuickAddValues } from '../../types/Congregation.types'
import { EMPTY_HOUSE_QUICK_ADD, toLookupOptions, toQuickAddHouseFields, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationHouseQuickAddSchema } from '../../validators/Congregation.validator'

export interface HouseQuickAddModalProps {
  kind: CongregationKindConfig
  /** The presence the house is added to. */
  presenceId: number
  /** The title of the page that opened it: the title of its toasts. */
  pageTitle: string
  /** The API added the house: the page selects the new id (and closes the dialog). */
  onSaved: (houseId: number) => void
  onClose: () => void
}

/**
 * Add House, the + of the House select on Upload Document and on Add Assignment (Residence): the name and the type of a new house of the presence, saved as the Houses tab
 * saves a new house (active, nothing else filled in; the rest is completed on the Houses tab). A refused save keeps the dialog open.
 */
export function HouseQuickAddModal({ kind, presenceId, pageTitle, onSaved, onClose }: HouseQuickAddModalProps) {
  //#region Hooks
  const create = useCreateCongregationHouse(kind, presenceId)
  const options = useCongregationHouseOptions(kind, presenceId)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CongregationHouseQuickAddValues>({
    mode: 'onChange',
    resolver: zodResolver(congregationHouseQuickAddSchema),
    defaultValues: EMPTY_HOUSE_QUICK_ADD,
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: CongregationHouseQuickAddValues) => {
    try {
      const result = await create.mutateAsync(toQuickAddHouseFields(values))
      notify.result(pageTitle, result)
      onSaved(result.data)
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<CongregationHouseQuickAddValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id={`dlgAdd${kind.label}House`} open onClose={onClose} title="Add House" size="sm">
      <Form id={`formAdd${kind.label}House`} onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField id="txtQuickAddHouseName" control={control} name="name" label="House Name" required autoFocus placeholder="Enter house name" maxLength={CONGREGATION_DETAIL_LIMITS.houseName} />
        <FormSelect
          id="ddlQuickAddHouseType"
          control={control}
          name="houseTypeId"
          label="House Type"
          required
          placeholder="Select house type"
          searchable={false}
          options={toLookupOptions(options.data?.houseTypes ?? [])}
          loading={options.isFetching}
        />
        <FormRequiredNote id="txtQuickAddHouseRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button id={`btnSaveAdd${kind.label}House`} type="submit" variant="primary" startIcon={<Icon as={Check} />} loading={isSubmitting}>Save</Button>
          <Button id={`btnCancelAdd${kind.label}House`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
