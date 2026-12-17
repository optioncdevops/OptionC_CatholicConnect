import { useState } from 'react'
import { PageHeader, Stack } from '@app/components/layout'
import { ChartColumn, List } from '@app/components/icons/fontAwesome'
import { Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { AI_USAGE_TABS } from '../utils/aiUsageUtils'
import { AIUsageDetailTab } from './partials/AIUsageDetailTab'
import { AIUsageSummaryTab } from './partials/AIUsageSummaryTab'

const PAGE_TITLE = 'AI Usage'

type AIUsageTab = (typeof AI_USAGE_TABS)[keyof typeof AI_USAGE_TABS]

/** The sections of the page, in the order they are shown. */
const TAB_ITEMS: TabItem<AIUsageTab>[] = [
  { key: AI_USAGE_TABS.summary, id: 'tabUsageSummary', label: 'Usage Summary', icon: <Icon as={ChartColumn} /> },
  { key: AI_USAGE_TABS.detail, id: 'tabUsageDetail', label: 'Usage Detail', icon: <Icon as={List} /> },
]

/** The tab ids the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIUsageTab, string>> = Object.freeze({ summary: 'tabUsageSummary', detail: 'tabUsageDetail' })

/**
 * The AI usage of the Acutis portal (menu "AI Usage", feature 21, staff only): the usage summary per customer for a date range and the usage detail of every request. Each section is a tab
 * of this one page (rule F-25); the data of a section is loaded only while its tab is open. The page only reads: the token limit of an API key is set on the key itself (AI Customers).
 */
export default function AIUsagePage() {
  //#region States
  const [tab, setTab] = useState<AIUsageTab>(AI_USAGE_TABS.summary)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The usage of each customer and every request of the AI assistant." />
      <Tabs id="tabsAIUsage" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsAIUsage" tabKey={tab} tabId={TAB_IDS[tab]}>
        {tab === AI_USAGE_TABS.summary && <AIUsageSummaryTab pageTitle={PAGE_TITLE} />}
        {tab === AI_USAGE_TABS.detail && <AIUsageDetailTab pageTitle={PAGE_TITLE} />}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
