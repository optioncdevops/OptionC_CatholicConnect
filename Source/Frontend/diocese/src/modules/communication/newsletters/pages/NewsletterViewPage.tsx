import { ArrowLeft, BookOpen, CalendarDays, Globe, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, CollapsibleCard, Icon, IconFact, PageSpinner, RecordHero, RecordSection } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { NewsletterCoverTile } from '../components/NewsletterCoverTile'
import { NewsletterOpenButton } from '../components/NewsletterOpenButton'
import { useNewsletterItem } from '../hooks/useNewsletter'
import { NEWSLETTERS_PATH, issueFileOf, newsletterIdFromState, newsletterIssueText, newsletterStatusName, newsletterStatusTone } from '../utils/newsletterUtils'

const PAGE_TITLE = 'Newsletter'

/**
 * One newsletter read only (`/view-newsletter`, the id in `location.state`), in the Communication view layout: the cover, the hero (issue date tile, status,
 * Current, Featured, the title, the publication and the issue as facts, the short description and Open: the issue file saved through the API, or the external
 * link in a new tab), then the publishing window and the audience (parishes and roles). Edit only where the API says `isEditable`.
 */
export default function NewsletterViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = newsletterIdFromState(state)
  const access = useFeatureAccess(NEWSLETTERS_PATH)
  const newsletter = useNewsletterItem(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={NEWSLETTERS_PATH} replace />
  if (newsletter.isLoading) return <PageSpinner />
  if (newsletter.error || !newsletter.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(newsletter.error)}</Alert>
  const { item, parishes, roles, files } = newsletter.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite && item.isEditable}>
              <Button id="btnEditNewsletter" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-newsletter', { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Button id="btnBackToNewsletters" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(NEWSLETTERS_PATH) }}>Back</Button>
          </Row>
        }
      />
      <RecordHero
        id="sectionNewsletterView"
        date={item.issueDate}
        badges={
          <>
            <Show when={item.isEditable}><Badge tone={newsletterStatusTone(item.status)} dot>{newsletterStatusName(item.status)}</Badge></Show>
            <Show when={item.isCurrent}><Badge tone="success">Current</Badge></Show>
            <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
          </>
        }
        title={item.title}
        subtitle={item.publicationName}
        facts={
          <>
            <IconFact id="txtNewsletterPublication" icon={BookOpen} label="Publication" value={item.publicationName} />
            <IconFact id="txtNewsletterIssue" icon={CalendarDays} label="Issue" value={newsletterIssueText(item.issuePeriod, item.issueDate)} />
          </>
        }
      >
        <Show when={item.shortDescription}>
          <RecordSection id="sectionNewsletterAbout" title="About The Newsletter">
            <Text id="txtNewsletterShortDescription" size="md" breakWords>{item.shortDescription}</Text>
          </RecordSection>
        </Show>
        <Row gap={2} wrap>
          <NewsletterOpenButton
            id="btnOpenNewsletter"
            newsletterId={item.id}
            title={item.title}
            fileName={issueFileOf(files)?.originalName}
            sourceType={item.sourceType}
            hasFile={item.hasFile}
            externalUrl={item.externalUrl}
            pageTitle={PAGE_TITLE}
          />
        </Row>
      </RecordHero>
      <Show when={item.hasCover}>
        <NewsletterCoverTile newsletterId={item.id} name={item.coverOriginalName ?? item.title} />
      </Show>
      <CollapsibleCard id="sectionNewsletterAudienceView" icon={Globe} title="Publishing And Audience">
        <Grid cols={4}>
          <Fact id="txtNewsletterPublishAt" label="Published At" value={formatDateTime(item.publishAt)} />
          <Fact id="txtNewsletterExpiresAt" label="Expires At" value={item.expiresAt ? formatDateTime(item.expiresAt) : 'No Expiration'} />
          <Fact id="txtNewsletterParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
          <Fact id="txtNewsletterRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
        </Grid>
      </CollapsibleCard>
    </Stack>
  )
  //#endregion
}
