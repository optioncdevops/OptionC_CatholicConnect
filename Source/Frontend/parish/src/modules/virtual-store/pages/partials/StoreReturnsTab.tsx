import { useMemo, useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { TabPanel, Tabs, type TabItem } from '@app/components/ui'
import type { StoreReturnsSubTab } from '../../types/StoreSales.types'
import { STORE_RETURNS_TABS } from '../../utils/storeSalesUtils'
import { NewReturnForm } from './NewReturnForm'
import { ReturnsListTab } from './ReturnsListTab'

export interface StoreReturnsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Returns And Refunds feature (121, the Admin and the Pastor by default): the New Return tab is shown. */
  canWrite: boolean
}

/**
 * The Returns tab of the staff page (feature 121): the list of returns and refunds and, for a role with Read/Write, New Return. A return takes the items back, refunds the customer
 * (recorded only; no gateway) and, for an item that is not damaged, puts it back into stock. It needs the approval of a role that holds this right.
 */
export function StoreReturnsTab({ pageTitle, canWrite }: StoreReturnsTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreReturnsSubTab>('list')
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<StoreReturnsSubTab>[]>(() => STORE_RETURNS_TABS.filter((item) => item.key === 'list' || canWrite).map((item) => ({ key: item.key, id: item.id, label: item.label })), [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtReturnsSubtitle" tone="muted">Take back items from a sale and record the refund. Only the Admin and the Pastor approve refunds unless the User Rights say otherwise.</Text>
      <Tabs id="tabsStoreReturns" items={tabs} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsStoreReturns" tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
        {tab === 'list' ? <ReturnsListTab pageTitle={pageTitle} /> : null}
        {tab === 'newReturn' ? <NewReturnForm pageTitle={pageTitle} onReturned={() => { setTab('list') }} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
