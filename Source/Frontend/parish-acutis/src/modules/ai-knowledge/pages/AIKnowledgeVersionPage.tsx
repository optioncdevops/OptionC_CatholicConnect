import { useState } from 'react'
import { ArrowLeft, Ban, BookOpen, ClipboardCheck, FileText, Upload } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, PrimaryCard, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { AIKnowledgeStatusBadge } from '../components/AIKnowledgeStatusBadge'
import { useAIKnowledgeVersion, useDiscardAIKnowledgeDraft, usePublishAIKnowledgeVersion } from '../hooks/useAIKnowledge'
import type { AIKnowledgeProblem } from '../types/AIKnowledge.types'
import { AI_KNOWLEDGE_DRAFT_STATUS, AI_KNOWLEDGE_PATHS, AI_KNOWLEDGE_VERSION_TABS, aiKnowledgePortalLabel, aiKnowledgeVersionIdFromState } from '../utils/aiKnowledgeUtils'
import { AIKnowledgeGlossaryTab } from './partials/AIKnowledgeGlossaryTab'
import { AIKnowledgePagesTab } from './partials/AIKnowledgePagesTab'
import { AIKnowledgeProblemsModal } from './partials/AIKnowledgeProblemsModal'
import { AIKnowledgeReviewTab } from './partials/AIKnowledgeReviewTab'

const PAGE_TITLE = 'AI Knowledge'

type AIKnowledgeVersionTab = (typeof AI_KNOWLEDGE_VERSION_TABS)[keyof typeof AI_KNOWLEDGE_VERSION_TABS]

/** The tab id the panel of each key points back at. */
const TAB_IDS: Readonly<Record<AIKnowledgeVersionTab, string>> = Object.freeze({ pages: 'tabKnowledgePages', glossary: 'tabKnowledgeGlossary', review: 'tabKnowledgeReview' })

/** The problems that stopped a publish and the API's message. */
interface PublishRefusal {
  problems: AIKnowledgeProblem[]
  message: string
}

/**
 * One knowledge version (`/ai-knowledge-version`, the id in `location.state`): its facts, its pages, its glossary and, for a draft, the changes against the Published version. A Published, Archived or
 * Discarded version is read-only. With the write right a draft can be published (after a confirmation; a 400 lists the problems in a table) or discarded (after a confirmation).
 */
export default function AIKnowledgeVersionPage() {
  //#region Hooks
  const navigate = useNavigate()
  const versionId = aiKnowledgeVersionIdFromState(useLocation().state)
  const access = useFeatureAccess(AI_KNOWLEDGE_PATHS.list)
  const { data: version, isLoading, error } = useAIKnowledgeVersion(versionId)
  const publish = usePublishAIKnowledgeVersion()
  const discard = useDiscardAIKnowledgeDraft()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AIKnowledgeVersionTab>(AI_KNOWLEDGE_VERSION_TABS.pages)
  const [confirming, setConfirming] = useState<'publish' | 'discard' | null>(null)
  const [refusal, setRefusal] = useState<PublishRefusal | null>(null)
  //#endregion

  //#region Functions
  const isDraft = version?.status === AI_KNOWLEDGE_DRAFT_STATUS
  const canEdit = isDraft && access.canWrite
  // The review section exists for a draft only: a version that is no longer a draft falls back to the pages.
  const activeTab = tab === AI_KNOWLEDGE_VERSION_TABS.review && !isDraft ? AI_KNOWLEDGE_VERSION_TABS.pages : tab
  const recordName = version ? `${aiKnowledgePortalLabel(version.portalCode)} version ${String(version.versionNumber)}` : undefined
  const tabs: TabItem<AIKnowledgeVersionTab>[] = [
    { key: AI_KNOWLEDGE_VERSION_TABS.pages, id: TAB_IDS.pages, label: 'Pages', icon: <Icon as={FileText} /> },
    { key: AI_KNOWLEDGE_VERSION_TABS.glossary, id: TAB_IDS.glossary, label: 'Glossary', icon: <Icon as={BookOpen} /> },
    ...(isDraft ? [{ key: AI_KNOWLEDGE_VERSION_TABS.review, id: TAB_IDS.review, label: 'Review Changes', icon: <Icon as={ClipboardCheck} /> }] : []),
  ]
  //#endregion

  //#region Handlers
  const confirmPublish = async () => {
    if (versionId === undefined) return
    try {
      const result = await publish.mutateAsync({ versionId })
      notify.result(PAGE_TITLE, result)
      if (result.data.problems.length > 0) setRefusal({ problems: result.data.problems, message: result.statusMessage })
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    } finally {
      setConfirming(null)
    }
  }

  const confirmDiscard = async () => {
    if (versionId === undefined) return
    try {
      notify.result(PAGE_TITLE, await discard.mutateAsync({ versionId }))
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    } finally {
      setConfirming(null)
    }
  }
  //#endregion

  //#region Render
  if (versionId === undefined) return <Navigate to={AI_KNOWLEDGE_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToAIKnowledge" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(AI_KNOWLEDGE_PATHS.list) }}>Back</Button>
            <Show when={canEdit}>
              <Button id="btnPublishAIKnowledge" startIcon={<Icon as={Upload} />} onClick={() => { setConfirming('publish') }}>Publish</Button>
              <Button id="btnDiscardAIKnowledge" variant="warning" startIcon={<Icon as={Ban} />} onClick={() => { setConfirming('discard') }}>Discard Draft</Button>
            </Show>
          </Row>
        }
      />
      <Show when={version}>
        <PrimaryCard id="cardAIKnowledgeVersion" title="Version Details">
          <Grid cols={4}>
            <Fact id="txtVersionPortal" label="Portal" value={version ? aiKnowledgePortalLabel(version.portalCode) : undefined} />
            <Fact id="txtVersionNumber" label="Version" value={version?.versionNumber} />
            <Fact id="txtVersionStatus" label="Status" value={version ? <AIKnowledgeStatusBadge status={version.status} /> : undefined} />
            <Fact id="txtVersionBuildLabel" label="Build Label" value={version?.buildLabel} />
            <Fact id="txtVersionPages" label="Pages" value={formatInteger(version?.pageCount)} />
            <Fact id="txtVersionTerms" label="Terms" value={formatInteger(version?.termCount)} />
            <Fact id="txtVersionCreated" label="Created" value={formatUtcDateTime(version?.createdAt)} />
            <Fact id="txtVersionPublished" label="Published" value={formatUtcDateTime(version?.publishedAt)} />
          </Grid>
        </PrimaryCard>
      </Show>
      <Tabs id="tabsAIKnowledgeVersion" items={tabs} value={activeTab} onChange={setTab} />
      <TabPanel tabsId="tabsAIKnowledgeVersion" tabKey={activeTab} tabId={TAB_IDS[activeTab]}>
        {activeTab === AI_KNOWLEDGE_VERSION_TABS.pages && <AIKnowledgePagesTab versionId={versionId} pageTitle={PAGE_TITLE} />}
        {activeTab === AI_KNOWLEDGE_VERSION_TABS.glossary && <AIKnowledgeGlossaryTab versionId={versionId} canEdit={canEdit} pageTitle={PAGE_TITLE} />}
        {activeTab === AI_KNOWLEDGE_VERSION_TABS.review && isDraft && <AIKnowledgeReviewTab versionId={versionId} pageTitle={PAGE_TITLE} />}
      </TabPanel>
      <ConfirmDialog
        id="dlgAIKnowledgePublish"
        open={confirming === 'publish'}
        title="Publish Version"
        message="Are you sure to publish this draft? The chat will start reading it for the portal."
        recordName={recordName}
        confirmLabel="Publish"
        tone="primary"
        loading={publish.isPending}
        onConfirm={() => { void confirmPublish() }}
        onCancel={() => { setConfirming(null) }}
      />
      <ConfirmDialog
        id="dlgAIKnowledgeDiscard"
        open={confirming === 'discard'}
        title="Discard Draft"
        message="Are you sure to discard this draft? Its changes will no longer be available to publish."
        recordName={recordName}
        confirmLabel="Discard"
        tone="warning"
        loading={discard.isPending}
        onConfirm={() => { void confirmDiscard() }}
        onCancel={() => { setConfirming(null) }}
      />
      {refusal ? <AIKnowledgeProblemsModal problems={refusal.problems} message={refusal.message} pageTitle={PAGE_TITLE} onClose={() => { setRefusal(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
