import { useMemo } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormMultiSelect, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveWorshipItem, useWorshipItem, useWorshipItemOptions } from '../../hooks/useWorshipPlanner'
import type { WorshipItemFormValues, WorshipItemOptions } from '../../types/WorshipPlanner.types'
import { emptyWorshipItem, lookupOptions, toWorshipItemFormValues, toWorshipItemInput } from '../../utils/worshipPlannerUtils'
import { WORSHIP_FIELD_LIMITS, WORSHIP_ITEM_STATUS_OPTIONS, worshipItemSchema } from '../../validators/WorshipPlanner.validator'

export interface ServiceItemDialogProps {
  serviceId: number
  /** The item to edit; undefined for an add. */
  itemId?: number
  nextOrderNo: number
  pageTitle: string
  onClose: () => void
}

/** "Add Schedule" / "Edit Schedule" (legacy `AddServiceItems`): loads the lists and, for an edit, the item, then shows the form. */
export function ServiceItemDialog({ serviceId, itemId, nextOrderNo, pageTitle, onClose }: ServiceItemDialogProps) {
  //#region Hooks
  const options = useWorshipItemOptions(serviceId)
  const item = useWorshipItem(itemId)
  //#endregion

  //#region Render
  const title = itemId === undefined ? 'Add Schedule' : 'Edit Schedule'
  const loading = options.isLoading || (itemId !== undefined && item.isLoading)
  const error = options.error ?? (itemId === undefined ? null : item.error)
  return (
    <Modal id="dlgWorshipItem" open onClose={onClose} title={title}>
      {loading ? <Skeleton /> : null}
      {!loading && error ? <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert> : null}
      {!loading && !error && options.data && (itemId === undefined || item.data)
        ? <ItemForm serviceId={serviceId} itemId={itemId} values={item.data ? toWorshipItemFormValues(item.data) : emptyWorshipItem(nextOrderNo)} options={options.data} pageTitle={pageTitle} onClose={onClose} />
        : null}
    </Modal>
  )
  //#endregion
}

/** The fields of the item dialog: title, duration, order number, team (of the service), songs (of the parish), led by and status. */
function ItemForm({ serviceId, itemId, values, options, pageTitle, onClose }: {
  serviceId: number; itemId?: number; values: WorshipItemFormValues; options: WorshipItemOptions; pageTitle: string; onClose: () => void
}) {
  //#region Hooks
  const save = useSaveWorshipItem()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<WorshipItemFormValues>({ resolver: zodResolver(worshipItemSchema), defaultValues: values })
  const teams = useMemo(() => lookupOptions(options.teams), [options.teams])
  const songs = useMemo(() => lookupOptions(options.songs), [options.songs])
  //#endregion

  //#region Handlers
  const onValid = async (v: WorshipItemFormValues) => {
    try {
      notify.result(pageTitle, await save.mutateAsync({ id: itemId, create: toWorshipItemInput(serviceId, v) }))
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<WorshipItemFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formWorshipItem" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
      <FormTextField control={control} id="txtItemTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={WORSHIP_FIELD_LIMITS.itemTitle} />
      <FormTextField control={control} id="txtItemDuration" name="duration" label="Duration" required placeholder="Enter duration" maxLength={WORSHIP_FIELD_LIMITS.duration} />
      <FormTextField control={control} id="txtItemOrderNo" name="orderNo" label="Order No" required inputMode="numeric" placeholder="Enter order no" maxLength={WORSHIP_FIELD_LIMITS.orderNoDigits} />
      <FormSelect control={control} id="ddlItemTeam" name="teamId" label="Team" required placeholder="Select team" options={teams} hint={teams.length === 0 ? 'Add a team on the Teams And Roles tab first.' : undefined} />
      <FormMultiSelect control={control} id="ddlItemSongs" name="songIds" label="Choose Song" placeholder="Select songs" options={songs} />
      <FormTextField control={control} id="txtItemLedBy" name="ledBy" label="Led By" required placeholder="Enter led by" maxLength={WORSHIP_FIELD_LIMITS.ledBy} />
      <FormSelect control={control} id="ddlItemStatus" name="statusId" label="Status" required placeholder="Select status" options={[...WORSHIP_ITEM_STATUS_OPTIONS]} />
      <FormRequiredNote id="txtItemRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Check} />} id="btnSaveWorshipItem" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelWorshipItem" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}