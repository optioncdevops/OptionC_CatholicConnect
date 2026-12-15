import { Save, X } from '@app/components/icons/fontAwesome'
import type { Control } from 'react-hook-form'
import { FormGrid, FormRequiredNote, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import type { StoreCartFormValues } from '../../types/StoreOrders.types'
import { STORE_ORDER_FIELD_LIMITS } from '../../validators/StoreOrders.validator'

export interface GiftRecipientModalProps {
  open: boolean
  control: Control<StoreCartFormValues>
  /** Called with Save: checks the gift fields and closes the dialog when they are valid. */
  onSave: () => void
  /** Called with Cancel and the close button. */
  onCancel: () => void
}

/** The Gift Recipient dialog of My Cart: who the order is for (name and e-mail address) and an optional message. The fields belong to the cart form, so the order keeps them. */
export function GiftRecipientModal({ open, control, onSave, onCancel }: GiftRecipientModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgGiftRecipient"
      open={open}
      onClose={onCancel}
      title="Gift Recipient"
      description="Tell us who this order is for."
      size="md"
      footer={(
        <>
          <Button id="btnSaveGiftRecipient" variant="primary" startIcon={<Icon as={Save} />} onClick={onSave}>Save</Button>
          <Button id="btnCancelGiftRecipient" variant="outline" startIcon={<Icon as={X} />} onClick={onCancel}>Cancel</Button>
        </>
      )}
    >
      <FormRequiredNote id="txtGiftRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormTextField control={control} id="txtCartGiftRecipientName" name="giftRecipientName" label="Recipient Name" required autoFocus placeholder="Enter recipient name" maxLength={STORE_ORDER_FIELD_LIMITS.giftRecipientName} autoComplete="off" />
        <FormTextField control={control} id="txtCartGiftRecipientEmail" name="giftRecipientEmail" label="Recipient Email" required placeholder="Enter recipient email" maxLength={STORE_ORDER_FIELD_LIMITS.giftRecipientEmail} inputMode="email" autoComplete="off" />
        <FormTextField control={control} id="txtCartGiftRecipientPhone" name="giftRecipientPhone" label="Recipient Phone" required inputFormat="phone" placeholder="Enter recipient phone" inputMode="tel" autoComplete="off" />
        <FormSpan>
          <FormTextarea control={control} id="txtaCartGiftMessage" name="giftMessage" label="Gift Message" placeholder="Enter a short message for the recipient" maxLength={STORE_ORDER_FIELD_LIMITS.giftMessage} rows={3} showCount />
        </FormSpan>
      </FormGrid>
    </Modal>
  )
  //#endregion
}
