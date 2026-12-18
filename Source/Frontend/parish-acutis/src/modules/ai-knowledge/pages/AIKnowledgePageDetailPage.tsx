import { useState } from 'react'
import { ArrowLeft, BookOpen, ClipboardCheck, FileText, History, Info, Link, ListChecks, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { AIKnowledgeChangedLines } from '../components/AIKnowledgeChangedLines'
import { AIKnowledgeStatusBadge } from '../components/AIKnowledgeStatusBadge'
import { useAIKnowledgePage } from '../hooks/useAIKnowledge'
import { AI_KNOWLEDGE_DRAFT_STATUS, AI_KNOWLEDGE_PAGE_TABS, AI_KNOWLEDGE_PATHS, aiKnowledgeKindLabel, aiKnowledgePageKeyFromState, aiKnowledgePortalLabel } from '../utils/aiKnowledgeUtils'
import { AIKnowledgePageActionsTab } from './partials/AIKnowledgePageActionsTab'
import { AIKnowledgePageEditModal } from './partials/AIKnowledgePageEditModal'
import { AIKnowledgePageFieldsTab } from './partials/AIKnowledgePageFieldsTab'
import { AIKnowledgePageFileRulesTab } from './partials/AIKnowledgePageFileRulesTab'
import { AIKnowledgePageRelatedTab } from './partials/AIKnowledgePageRelatedTab'

const PAGE_TITLE = 'AI Knowledge'

type AIKnowledgePageTab = (typeof AI_KNOWLEDGE_PAGE_TABS)[keyof typeof AI_KNOWLEDGE_PAGE_TABS]

/** The tab id the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIKnowledgePageTab, string>> = Object.freeze({
  overview: 'tabKnowledgePageOverview',
  fields: 'tabKnowledgePageFields',
  actions: 'tabKnowledgePageActions',
  files: 'tabKnowledgePageFiles',
  related: 'tabKnowledgePageRelated',
  pack: 'tabKnowledgePagePack',
  changes: 'tabKnowledgePageChanges',
})

/**
 * One page of the knowledge catalog (`/ai-knowledge-page`, the version id and page code in `location.state`): its texts, fields, actions, file rules, related pages and the pack text the chat reads,
 * all read-only for a Published, Archived or Discarded version. On a draft, with the write right, "Edit Page" changes the Spanish title and the purposes, a field's sensitivity can be changed, and the
 * Changed Lines section shows how the page's pack differs from the Published version.
 */
export default function AIKnowledgePageDetailPage() {
  //#region Hooks
  const navigate = useNavigate()
  const pageKey = aiKnowledgePageKeyFromState(useLocation().state)
  const access = useFeatureAccess(AI_KNOWLEDGE_PATHS.list)
  const { data, isLoading, error } = useAIKnowledgePage(pageKey)
  //#endregion

  //#region States
  const [tab, setTab] = useState<AIKnowledgePageTab>(AI_KNOWLEDGE_PAGE_TABS.overview)
  const [editing, setEditing] = useState(false)
  //#endregion

  //#region Functions
  const page = data?.page
  const isDraft = page?.versionStatus === AI_KNOWLEDGE_DRAFT_STATUS
  const canEdit = isDraft && access.canWrite
  const tabs: TabItem<AIKnowledgePageTab>[] = [
    { key: AI_KNOWLEDGE_PAGE_TABS.overview, id: TAB_IDS.overview, label: 'Overview', icon: <Icon as={Info} /> },
    { key: AI_KNOWLEDGE_PAGE_TABS.fields, id: TAB_IDS.fields, label: 'Fields', icon: <Icon as={ListChecks} />, badge: data ? formatInteger(data.fields.length) : undefined },
    { key: AI_KNOWLEDGE_PAGE_TABS.actions, id: TAB_IDS.actions, label: 'Actions', icon: <Icon as={ClipboardCheck} />, badge: data ? formatInteger(data.actions.length) : undefined },
    { key: AI_KNOWLEDGE_PAGE_TABS.files, id: TAB_IDS.files, label: 'File Rules', icon: <Icon as={FileText} />, badge: data ? formatInteger(data.fileRules.length) : undefined },
    { key: AI_KNOWLEDGE_PAGE_TABS.related, id: TAB_IDS.related, label: 'Related Pages', icon: <Icon as={Link} />, badge: data ? formatInteger(data.relatedPages.length) : undefined },
    { key: AI_KNOWLEDGE_PAGE_TABS.pack, id: TAB_IDS.pack, label: 'Pack Text', icon: <Icon as={BookOpen} /> },
    ...(isDraft ? [{ key: AI_KNOWLEDGE_PAGE_TABS.changes, id: TAB_IDS.changes, label: 'Changed Lines', icon: <Icon as={History} /> }] : []),
  ]
  // The changed lines exist for a draft only: a page that is not in a draft falls back to the overview.
  const activeTab = tab === AI_KNOWLEDGE_PAGE_TABS.changes && !isDraft ? AI_KNOWLEDGE_PAGE_TABS.overview : tab
  //#endregion

  //#region Render
  if (pageKey === undefined) return <Navigate to={AI_KNOWLEDGE_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToAIKnowledgeVersion" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(AI_KNOWLEDGE_PATHS.version, { state: { versionId: pageKey.versionId } }) }}>Back</Button>
            <Show when={canEdit}>
              <Button id="btnEditAIKnowledgePage" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit Page</Button>
            </Show>
          </Row>
        }
      />
      <Tabs id="tabsAIKnowledgePage" items={tabs} value={activeTab} onChange={setTab} />
      <TabPanel tabsId="tabsAIKnowledgePage" tabKey={activeTab} tabId={TAB_IDS[activeTab]}>
        <Show when={data}>
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.overview && page && (
            <PrimaryCard id="cardAIKnowledgePage" title={page.titleEn}>
              <Stack gap={4}>
                <Grid cols={3}>
                  <Fact id="txtPageCode" label="Code" value={page.code} />
                  <Fact id="txtPageKind" label="Kind" value={<Badge tone={page.kind === 0 ? 'info' : 'neutral'}>{aiKnowledgeKindLabel(page.kind)}</Badge>} />
                  <Fact id="txtPageRoute" label="Route" value={page.routePath} />
                  <Fact id="txtPagePortal" label="Portal" value={aiKnowledgePortalLabel(page.portalCode)} />
                  <Fact id="txtPageVersionStatus" label="Version Status" value={<AIKnowledgeStatusBadge status={page.versionStatus} />} />
                  <Fact id="txtPageParent" label="Parent" value={page.parentCode} />
                  <Fact id="txtPageTitleEn" label="Title (English)" value={page.titleEn} />
                  <Fact id="txtPageTitleEs" label="Title (Spanish)" value={page.titleEs} />
                  <Fact id="txtPagePackTokens" label="Pack Tokens" value={formatInteger(page.packTokenEstimate)} />
                  <Fact id="txtPageSortOrder" label="Sort Order" value={page.sortOrder} />
                  <Fact id="txtPageUpdated" label="Updated" value={formatUtcDateTime(page.updatedAt)} />
                </Grid>
                <Fact id="txtPagePurposeEn" label="Purpose (English)" value={page.purposeEn} multiline />
                <Fact id="txtPagePurposeEs" label="Purpose (Spanish)" value={page.purposeEs} multiline />
              </Stack>
            </PrimaryCard>
          )}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.fields && data && <AIKnowledgePageFieldsTab pageKey={pageKey} fields={data.fields} canEdit={canEdit} pageTitle={PAGE_TITLE} />}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.actions && data && <AIKnowledgePageActionsTab actions={data.actions} />}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.files && data && <AIKnowledgePageFileRulesTab fileRules={data.fileRules} />}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.related && data && <AIKnowledgePageRelatedTab relatedPages={data.relatedPages} />}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.pack && page && (
            <PrimaryCard id="cardAIKnowledgePagePack" title="Pack Text" description="The exact text the chat reads for this page. It is rebuilt from the page and its fields, actions and file rules.">
              <Fact id="txtPagePackText" label="Pack Text" value={page.packText} multiline />
            </PrimaryCard>
          )}
          {activeTab === AI_KNOWLEDGE_PAGE_TABS.changes && isDraft && <AIKnowledgeChangedLines pageKey={pageKey} pageTitle={PAGE_TITLE} />}
        </Show>
      </TabPanel>
      {editing && page ? <AIKnowledgePageEditModal page={page} pageTitle={PAGE_TITLE} onClose={() => { setEditing(false) }} /> : null}
    </Stack>
  )
  //#endregion
}
