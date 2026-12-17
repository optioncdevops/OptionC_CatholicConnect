import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { DateRangeField, Select, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { GraduationCap, ThumbsUp } from '@app/components/icons/fontAwesome'
import { Alert, Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useAIFeedbackSummary } from '../hooks/useAIFeedback'
import {
  AI_FEEDBACK_PORTAL_OPTIONS, AI_FEEDBACK_TABS, AI_FEEDBACK_TYPE_OPTIONS, defaultFeedbackFilters, toFeedbackScopeQuery, type AIFeedbackFilters,
} from '../utils/aiFeedbackUtils'
import { validateFeedbackRange } from '../validators/AIFeedback.validator'
import { AIFeedbackLearningTab } from './partials/AIFeedbackLearningTab'
import { AIFeedbackRatingsTab } from './partials/AIFeedbackRatingsTab'
import { AIFeedbackSummaryCards } from './partials/AIFeedbackSummaryCards'

const PAGE_TITLE = 'AI Feedback'

type AIFeedbackTab = (typeof AI_FEEDBACK_TABS)[keyof typeof AI_FEEDBACK_TABS]

/** The sections of the page, in the order they are shown. */
const TAB_ITEMS: TabItem<AIFeedbackTab>[] = [
  { key: AI_FEEDBACK_TABS.ratings, id: 'tabFeedbackRatings', label: 'Ratings', icon: <Icon as={ThumbsUp} /> },
  { key: AI_FEEDBACK_TABS.learning, id: 'tabFeedbackLearning', label: 'Learning', icon: <Icon as={GraduationCap} /> },
]

/** The tab ids the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIFeedbackTab, string>> = Object.freeze({ ratings: 'tabFeedbackRatings', learning: 'tabFeedbackLearning' })

/** The ratings start with the newest first until the person sorts by another column; the column id is the sort key the API whitelists. */
const RATINGS_START_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'CreatedAt', desc: true }] }

/** The learning list starts with the most asked questions; the column id is the sort key the API whitelists. */
const LEARNING_START_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'AskCount', desc: true }] }

/**
 * The AI feedback of the chat users (menu "AI Feedback" of the AI Integration group, staff only): the thumbs up and down they gave and how the feedback feeds the learned FAQ (a question with enough
 * thumbs up becomes a FAQ answer sooner and then costs no tokens; a question with more thumbs down than up is never learned; a FAQ answer that gets a thumbs down is flagged for staff review). The
 * date range, customer type and portal drive the figures and the Ratings tab; the Learning tab follows the portal. Each section is a tab of this one page (rule F-25) and its data is loaded only
 * while its tab is open. The page only reads.
 */
export default function AIFeedbackPage() {
  //#region States
  const [tab, setTab] = useState<AIFeedbackTab>(AI_FEEDBACK_TABS.ratings)
  const [filters, setFilters] = useState<AIFeedbackFilters>(defaultFeedbackFilters)
  const [ratingsState, setRatingsState] = useState<TableState>(RATINGS_START_STATE)
  const [learningState, setLearningState] = useState<TableState>(LEARNING_START_STATE)
  //#endregion

  //#region Functions
  // The figures and the ratings wait until the range is valid (both dates, in order, within the API's longest range).
  const rangeError = validateFeedbackRange(filters.range.from, filters.range.to)
  const summary = useAIFeedbackSummary(toFeedbackScopeQuery(filters), rangeError === undefined)
  //#endregion

  //#region Handlers
  /** A filter control: every change returns both tables to their first page. */
  const handleFilterChange = <K extends keyof AIFeedbackFilters>(name: K) => (value: AIFeedbackFilters[K]) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setRatingsState((current) => ({ ...current, pageIndex: 0 }))
    setLearningState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleRangeChange = (range: DateRange) => { handleFilterChange('range')(range) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The thumbs up and down users gave the AI assistant, and how they help it learn FAQ answers." />
      <FilterBar>
        <DateRangeField id="dtpFeedbackRange" label="Date Range" value={filters.range} onChange={handleRangeChange} error={rangeError} />
        <Select id="filterFeedbackType" label="Customer Type" placeholder="All Types" searchable={false} value={filters.tenantType} options={[...AI_FEEDBACK_TYPE_OPTIONS]} onChange={handleFilterChange('tenantType')} />
        <Select id="filterFeedbackPortal" label="Portal" placeholder="All Portals" searchable={false} value={filters.portal} options={[...AI_FEEDBACK_PORTAL_OPTIONS]} onChange={handleFilterChange('portal')} />
      </FilterBar>
      <Show when={summary.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
      </Show>
      <AIFeedbackSummaryCards summary={summary.data} loading={summary.isLoading} />
      <Tabs id="tabsAIFeedback" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsAIFeedback" tabKey={tab} tabId={TAB_IDS[tab]}>
        {tab === AI_FEEDBACK_TABS.ratings && <AIFeedbackRatingsTab pageTitle={PAGE_TITLE} filters={filters} rangeError={rangeError} state={ratingsState} onStateChange={setRatingsState} />}
        {tab === AI_FEEDBACK_TABS.learning && <AIFeedbackLearningTab pageTitle={PAGE_TITLE} filters={filters} state={learningState} onStateChange={setLearningState} />}
      </TabPanel>
    </Stack>
  )
  //#endregion
}
