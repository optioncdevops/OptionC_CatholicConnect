import { useState } from 'react'
import { Building2, Hash, Layers, Plus } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AI_PROVIDER_PATHS, AI_PROVIDER_TABS } from '../utils/aiProviderUtils'
import { AIModelsTab } from './partials/AIModelsTab'
import { AIProviderAddModal } from './partials/AIProviderAddModal'
import { AIProvidersTab } from './partials/AIProvidersTab'
import { AITokenWeightsTab } from './partials/AITokenWeightsTab'

const PAGE_TITLE = 'AI Providers & Models'

type AIProviderTab = (typeof AI_PROVIDER_TABS)[keyof typeof AI_PROVIDER_TABS]

/** The sections of the page, in the order they are shown. */
const TAB_ITEMS: TabItem<AIProviderTab>[] = [
  { key: AI_PROVIDER_TABS.providers, id: 'tabAIProviders', label: 'Providers', icon: <Icon as={Building2} /> },
  { key: AI_PROVIDER_TABS.models, id: 'tabAIModels', label: 'Models', icon: <Icon as={Layers} /> },
  { key: AI_PROVIDER_TABS.weights, id: 'tabAITokenWeights', label: 'Token Weights', icon: <Icon as={Hash} /> },
]

/** The tab id the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIProviderTab, string>> = Object.freeze({ providers: 'tabAIProviders', models: 'tabAIModels', weights: 'tabAITokenWeights' })

/**
 * The AI providers and models (menu "AI Providers & Models", feature 28, staff only): the providers, their models and the token weights, as the tabs of one page (rule F-25). A model
 * has no cost figure: the token limit of an API key is set on the key itself (AI Customers, AI Keys).
 */
export default function AIProviderPage() {
  //#region Hooks
  const access = useFeatureAccess(AI_PROVIDER_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<AIProviderTab>(AI_PROVIDER_TABS.providers)
  const [addingProvider, setAddingProvider] = useState(false)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Providers, their models, and token weights."
        actions={
          <Show when={access.canWrite && tab === AI_PROVIDER_TABS.providers}>
            <Button id="btnAddAIProvider" startIcon={<Icon as={Plus} />} onClick={() => { setAddingProvider(true) }}>Add Provider</Button>
          </Show>
        }
      />
      <Tabs id="tabsAIProviders" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsAIProviders" tabKey={tab} tabId={TAB_IDS[tab]}>
        {tab === AI_PROVIDER_TABS.providers && <AIProvidersTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === AI_PROVIDER_TABS.models && <AIModelsTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === AI_PROVIDER_TABS.weights && <AITokenWeightsTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
      </TabPanel>
      <AIProviderAddModal open={addingProvider} pageTitle={PAGE_TITLE} onClose={() => { setAddingProvider(false) }} />
    </Stack>
  )
  //#endregion
}
