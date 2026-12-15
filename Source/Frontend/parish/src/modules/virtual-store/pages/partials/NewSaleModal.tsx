import { Modal } from '@app/components/ui'
import { NewSaleForm } from './NewSaleForm'

export interface NewSaleModalProps {
  /** Whether the dialog is open. */
  open: boolean
  pageTitle: string
  onClose: () => void
  /** Called with the id of the sale that was just recorded, so its receipt can open. */
  onSold: (saleId: number) => void
}

/** The New Sale dialog of the Receipts page (right 120 Write): the staff member picks the items and takes the payment (cash, card, check or other) for a walk-in customer or a member. */
export function NewSaleModal({ open, pageTitle, onClose, onSold }: NewSaleModalProps) {
  return (
    <Modal id="dlgNewSale" open={open} onClose={onClose} title="New Sale" size="2xl">
      {open && <NewSaleForm pageTitle={pageTitle} onSold={onSold} onCancel={onClose} />}
    </Modal>
  )
}
