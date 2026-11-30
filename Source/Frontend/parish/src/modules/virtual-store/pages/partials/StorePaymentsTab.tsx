import { useState } from 'react'
import { Stack } from '@app/components/layout'
import { TabPanel, Tabs } from '@app/components/ui'
import type { StorePaymentsSubTab } from '../../types/StorePayment.types'
import { STORE_PAYMENTS_TABS } from '../../utils/storePaymentUtils'
import { PaymentQueueTab } from './PaymentQueueTab'
import { PaymentReportTab } from './PaymentReportTab'

export interface StorePaymentsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Online Payment feature (126) and on Store Returns (121): a refund can be requested, sent again or closed by hand. */
  canRefund: boolean
}

/** The Payments tab of the staff page (feature 126): the Payment Queue and the Payment Report. The payment settings and the merchant account are in the Store Settings tab. Refunds are made from the payment dialog of the queue. */
export function StorePaymentsTab({ pageTitle, canRefund }: StorePaymentsTabProps) {
  //#region States
  const [tab, setTab] = useState<StorePaymentsSubTab>('queue')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Tabs id="tabsStorePayments" items={STORE_PAYMENTS_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label }))} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsStorePayments" tabKey={tab} tabId={STORE_PAYMENTS_TABS.find((item) => item.key === tab)?.id}>
        {tab === 'queue' ? <PaymentQueueTab pageTitle={pageTitle} canRefund={canRefund} /> : null}
        {tab === 'report' ? <PaymentReportTab pageTitle={pageTitle} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
