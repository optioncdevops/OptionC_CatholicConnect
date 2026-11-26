import { Modal } from '@app/components/ui'
import type { StoreItemRow } from '../../types/VirtualStore.types'
import { StoreQuantityGridForm } from './StoreQuantityGridForm'

export interface StoreQuantityGridModalProps {
  /** The selected items; an empty list keeps the dialog closed. */
  rows: StoreItemRow[]
  pageTitle: string
  onClose: () => void
}

/** "Update Quantities": the quantity grid of the selected items of the Items grid (at most 200, as the API allows), in a dialog. */
export function StoreQuantityGridModal({ rows, pageTitle, onClose }: StoreQuantityGridModalProps) {
  //#region Render
  return (
    <Modal id="dlgStoreQuantities" open={rows.length > 0} onClose={onClose} title="Update Quantities" description={`${String(rows.length)} Selected Items`} size="lg">
      {rows.length > 0 ? <StoreQuantityGridForm key={rows.map((row) => row.id).join('-')} rows={rows} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
