import { useState } from 'react'
import { Eye, ListChecks, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AI_RULE_PATHS, AI_RULE_TABS } from '../utils/aiRuleUtils'
import { AIRulesPackTab } from './partials/AIRulesPackTab'
import { AIRulesTab } from './partials/AIRulesTab'

const PAGE_TITLE = 'AI Rules'

type AIRuleTab = (typeof AI_RULE_TABS)[keyof typeof AI_RULE_TABS]

/** The sections of the page, in the order they are shown. */
const TAB_ITEMS: TabItem<AIRuleTab>[] = [
  { key: AI_RULE_TABS.rules, id: 'tabAIRules', label: 'Rules', icon: <Icon as={ListChecks} /> },
  { key: AI_RULE_TABS.pack, id: 'tabAIRulesPack', label: 'Rules Pack Preview', icon: <Icon as={Eye} /> },
]

/** The tab id the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIRuleTab, string>> = Object.freeze({ rules: 'tabAIRules', pack: 'tabAIRulesPack' })

/**
 * The guardrail rules of the AI assistant (menu "AI Rules", feature 25, staff only): the rule list with its filters, the history and the activate and deactivate actions, and the Rules Pack Preview
 * with the exact text the chat reads. The locked baseline rules are view-only; there is no delete. Each section is a tab of this one page (rule F-25).
 */
export default function AIRuleListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(AI_RULE_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<AIRuleTab>(AI_RULE_TABS.rules)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite}>
              <Button id="btnAddAIRule" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(AI_RULE_PATHS.add) }}>Add Rule</Button>
            </Show>
          </Row>
        }
      />
      <Tabs id="tabsAIRules" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsAIRules" tabKey={tab} tabId={TAB_IDS[tab]}>
        {tab === AI_RULE_TABS.rules && <AIRulesTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
        {tab === AI_RULE_TABS.pack && <AIRulesPackTab pageTitle={PAGE_TITLE} />}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
