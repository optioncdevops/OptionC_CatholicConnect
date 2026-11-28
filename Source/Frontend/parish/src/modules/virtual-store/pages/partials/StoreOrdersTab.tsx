import { OrderQueueTab } from './OrderQueueTab'

export interface StoreOrdersTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123): an order can be moved on, completed, extended or cancelled. */
  canWrite: boolean
}

/** The Orders tab of the staff page (feature 123): the Order Queue. The order and delivery settings are in the Store Settings tab. */
export function StoreOrdersTab({ pageTitle, canWrite }: StoreOrdersTabProps) {
  //#region Render
  return <OrderQueueTab pageTitle={pageTitle} canWrite={canWrite} />
  //#endregion
}
